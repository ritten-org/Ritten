using Ritten.Contracts;
using Ritten.Contracts.FileSystem;
using Ritten.Reporting;
using Ritten.Reporting.Sinks;
using Ritten.Tests.Support;

namespace Ritten.Tests.Reporting;

public class FilePullRequestArtifactSinkTests
{
    private readonly IFileSystem _fileSystem = Substitute.For<IFileSystem>();
    private readonly MemoryDirectory _directory = new($"/repo/artifacts/{FilePullRequestArtifactSink.DirectoryName}");

    public FilePullRequestArtifactSinkTests()
    {
        _fileSystem.Artifacts.GetDirectory(FilePullRequestArtifactSink.DirectoryName).Returns(_directory);
        _fileSystem.ProjectRoot.Returns(new MemoryDirectory("/repo"));
    }

    [Fact]
    public async Task WritesEachArtifactToAFileNamedForIt()
    {
        await Sink().Publish(
            [
                new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "## Tests"),
                new PullRequestArtifact(PullRequestArtifactName.From("Code Health"), "<html></html>") { Format = PullRequestArtifactFormat.Html }
            ],
            TestContext.Current.CancellationToken);

        _directory.Created.ShouldBeTrue();
        _directory.File("tests.md").Text.ShouldBe("## Tests");
        _directory.File("code-health.html").Text.ShouldBe("<html></html>");
    }

    [Fact]
    public async Task KeepsAReportArtifactApartFromReportMd()
    {
        // The artifacts get a directory of their own, so the report artifact can't overwrite the report's own file.
        await Sink().Publish([new PullRequestArtifact(PullRequestArtifactName.From("Report"), "x")], TestContext.Current.CancellationToken);

        _directory.File("report.md").Text.ShouldBe("x");
        FilePullRequestArtifactSink.DirectoryName.ShouldNotBeEmpty();
    }

    private FilePullRequestArtifactSink Sink() => new(Substitute.For<IWorkflowLog>(), _fileSystem);
}
