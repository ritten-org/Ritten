using Microsoft.Extensions.Options;
using Ritten.Contracts;
using Ritten.Contracts.FileSystem;
using Ritten.Npm;
using Ritten.Npm.Steps;
using Ritten.Reporting;
using Ritten.Tests.Support;

namespace Ritten.Tests.Npm;

/// <summary>
/// Reading, gating, packing and publishing an npm package, each step on its own.
/// </summary>
public class NpmPublishStepsTests
{
    private static readonly NpmProject Project = new("ui");
    private static readonly NpmRegistry Registry = new NpmRegistry("https://registry.example.org/").WithToken("s3cret");
    private static readonly IFile Tarball = new MemoryDirectory("/artifacts").File("lab-ui-1.0.4.tgz");

    private readonly INpm _npm = Substitute.For<INpm>();
    private readonly IWorkflowPrompt _prompt = Substitute.For<IWorkflowPrompt>();
    private readonly IWorkflowReport _report = Substitute.For<IWorkflowReport>();
    private readonly ReportSection _release = new(SectionName.Release);
    private readonly NpmOptions _options = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public NpmPublishStepsTests()
    {
        _report.Section(SectionName.Release).Returns(_release);
        _npm.ReadManifest(Project, Arg.Any<CancellationToken>()).Returns(new NpmManifest("@lab/ui", "1.0.4"));
    }

    [Fact]
    public async Task Authenticate_UsesTheConfiguredToken_WithoutAsking()
    {
        _options.Token = "from-env";

        var result = await Authenticate().Run(new NpmReleaseSettings { Registry = "https://registry.example.org/" }, Ct);

        result.Value.ShouldBe(new NpmRegistry("https://registry.example.org/").WithToken("from-env"));
        await _prompt.DidNotReceiveWithAnyArgs().Secret(default!, Ct);
    }

    [Fact]
    public async Task Authenticate_ReadsAsAnyone_InADryRun()
    {
        var result = await Authenticate(dryRun: true).Run(new NpmReleaseSettings(), Ct);

        result.Value.ShouldNotBeNull().Token.ShouldBeNull();
        await _prompt.DidNotReceiveWithAnyArgs().Secret(default!, Ct);
    }

    [Fact]
    public async Task Authenticate_Fails_WithNoTerminalToAskAt()
    {
        _prompt.IsInteractive.Returns(false);

        var result = await Authenticate().Run(new NpmReleaseSettings(), Ct);

        result.Outcome.Errors.ShouldNotBeNull().ShouldHaveSingleItem().Message.ShouldContain(NpmOptions.TokenVariable);
    }

    [Fact]
    public async Task Authenticate_AsksAtTheTerminal_WhenInteractive()
    {
        _prompt.IsInteractive.Returns(true);
        _prompt.Secret(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns("typed");

        (await Authenticate().Run(new NpmReleaseSettings(), Ct)).Value.ShouldNotBeNull().Token.ShouldBe("typed");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Read_SaysWhetherTheProjectsVersionIsOnTheRegistry(bool published)
    {
        _npm.PublishedVersions(Registry, "@lab/ui", Arg.Any<CancellationToken>()).Returns(published ? ["1.0.3", "1.0.4"] : ["1.0.3"]);

        var result = await new NpmRead(Substitute.For<IWorkflowLog>(), _npm).Run(Registry, Project, Ct);

        result.Value.ShouldBe(new NpmPublication("@lab/ui", "1.0.4", published));
    }

    [Fact]
    public void Gate_StopsSuccessfully_WhenTheVersionIsPublished()
    {
        var gate = new NpmReleasableGate(Substitute.For<IWorkflowLog>());

        gate.Run(new NpmPublication("@lab/ui", "1.0.4", true)).ShouldBe(StepResult.NothingToDo);
        gate.Run(new NpmPublication("@lab/ui", "1.0.4", false)).ShouldBe(StepResult.Successful);
    }

    [Fact]
    public async Task Pack_PacksIntoTheArtifacts()
    {
        var fileSystem = Substitute.For<IFileSystem>();
        var artifacts = new MemoryDirectory("/artifacts");
        fileSystem.Artifacts.Returns(artifacts);
        var packed = new NpmPackage("@lab/ui", "1.0.4", Tarball);
        _npm.Pack(Project, artifacts, Arg.Any<CancellationToken>()).Returns(packed);

        (await new NpmPack(Substitute.For<IWorkflowLog>(), fileSystem, _npm).Run(Project, Ct)).Value.ShouldBe(packed);
    }

    [Fact]
    public async Task Publish_PublishesAnUnpublishedVersion_AndReportsIt()
    {
        var package = new NpmPackage("@lab/ui", "1.0.4", Tarball);

        var result = await Publish().Run(Registry, package, new NpmPublication("@lab/ui", "1.0.4", false), Ct);

        result.ShouldBe(StepResult.Successful);
        await _npm.Received(1).Publish(Registry, package, Arg.Any<CancellationToken>());
        _release.Tone.ShouldBe(ReportTone.Success);
    }

    [Fact]
    public async Task Publish_LeavesAPublishedVersionAlone()
    {
        var result = await Publish().Run(Registry, new NpmPackage("@lab/ui", "1.0.4", Tarball), new NpmPublication("@lab/ui", "1.0.4", true), Ct);

        result.ShouldBe(StepResult.Successful);
        await _npm.DidNotReceiveWithAnyArgs().Publish(default!, default!, Ct);
    }

    [Fact]
    public async Task Publish_Fails_WhenWhatWasPackedIsNotWhatWasRead()
    {
        var result = await Publish().Run(Registry, new NpmPackage("@lab/ui", "1.0.5", Tarball), new NpmPublication("@lab/ui", "1.0.4", false), Ct);

        result.IsFailure.ShouldBeTrue();
        await _npm.DidNotReceiveWithAnyArgs().Publish(default!, default!, Ct);
    }

    private NpmAuthenticate Authenticate(bool dryRun = false) =>
        new(new WorkflowJob("npm-package", "deploy", DryRun: dryRun), Substitute.For<IWorkflowLog>(), Options.Create(_options), _prompt);

    private NpmPublish Publish() => new(Substitute.For<IWorkflowLog>(), _npm, _report);
}
