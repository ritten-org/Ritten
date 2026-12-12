using Ritten.Commands;
using Ritten.Npm;
using Ritten.Tests.Support;

namespace Ritten.Tests.Npm;

/// <summary>
/// What the npm client runs to read, version, pack and publish a package, and what it makes of npm's answers.
/// </summary>
public class NpmPublishingTests
{
    private const string Url = "https://code.example.dev/api/packages/owner/npm/";
    private static readonly NpmProject Project = new("ui");
    private static readonly NpmRegistry Registry = new(Url);

    private readonly FakeCommandRunner _commands = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Ritten.Npm.Npm Npm() => new(_commands);

    [Fact]
    public async Task ReadManifest_AsksNpmForTheNameAndVersion()
    {
        _commands.Respond(command => command.Arguments.Contains("pkg"), new CommandResult(0, """{ "name": "@lab/ui", "version": "1.0.3" }""", ""));

        var manifest = await Npm().ReadManifest(Project, Ct);

        manifest.ShouldBe(new NpmManifest("@lab/ui", "1.0.3"));
        _commands.Executed.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            command => command.Arguments.ShouldBe(["pkg", "get", "name", "version", "--json"]),
            command => command.WorkingDirectory.ShouldBe("ui"),
            command => command.Effect.ShouldBe(CommandEffect.None));
    }

    [Fact]
    public async Task ReadManifest_Throws_WhenThePackageJsonNamesNoPackage()
    {
        _commands.Respond(command => command.Arguments.Contains("pkg"), new CommandResult(0, """{ "version": "1.0.3" }""", ""));

        await Should.ThrowAsync<InvalidOperationException>(() => Npm().ReadManifest(Project, Ct));
    }

    [Fact]
    public async Task SetVersion_ChangesThePackageJson_WithNoCommitOrTag()
    {
        await Npm().SetVersion(Project, "1.0.4", Ct);

        _commands.Executed.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            command => command.Arguments.ShouldBe(["version", "1.0.4", "--no-git-tag-version", "--allow-same-version", "--ignore-scripts"]),
            command => command.WorkingDirectory.ShouldBe("ui"),
            command => command.Effect.ShouldBe(CommandEffect.Change));
    }

    [Fact]
    public async Task PublishedVersions_AsksTheRegistryAgain_AndThatRegistryForThePackagesScope()
    {
        _commands.Respond(command => command.Arguments.Contains("view"), new CommandResult(0, """["1.0.1", "1.0.2"]""", ""));

        var versions = await Npm().PublishedVersions(Registry, "@lab/ui", Ct);

        versions.ShouldBe(["1.0.1", "1.0.2"]);
        _commands.Executed.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            command => command.Arguments.ShouldBe(["view", "@lab/ui", "versions", "--json", "--prefer-online", "--registry", Url, $"--@lab:registry={Url}"]),
            command => command.Effect.ShouldBe(CommandEffect.None),
            command => command.EnvironmentVariables.Count.ShouldBe(0));
    }

    [Fact]
    public async Task PublishedVersions_ReadsOneVersion_WhichNpmWritesAlone()
    {
        _commands.Respond(command => command.Arguments.Contains("view"), new CommandResult(0, "\"1.0.1\"", ""));

        (await Npm().PublishedVersions(Registry, "left-pad", Ct)).ShouldBe(["1.0.1"]);
        _commands.Executed.ShouldHaveSingleItem().Arguments.ShouldNotContain(argument => argument.Contains(":registry=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PublishedVersions_AreNone_WhenTheRegistryHasNoSuchPackage()
    {
        _commands.Respond(command => command.Arguments.Contains("view"), new CommandResult(1, """{ "error": { "code": "E404", "summary": "Not Found" } }""", "npm error 404"));

        (await Npm().PublishedVersions(Registry, "@lab/ui", Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task PublishedVersions_Throw_WhenTheRegistryCannotBeRead()
    {
        _commands.Respond(command => command.Arguments.Contains("view"), new CommandResult(1, """{ "error": { "code": "E401", "summary": "401 Unauthorized" } }""", ""));

        var error = await Should.ThrowAsync<InvalidOperationException>(() => Npm().PublishedVersions(Registry, "@lab/ui", Ct));

        error.Message.ShouldContain("401 Unauthorized");
    }

    [Fact]
    public async Task ATokenReachesNpm_ThroughTheEnvironmentAlone_NamedByAConfigOfTheCommandsOwn()
    {
        string? config = null;
        string? npmrc = null;
        _commands.Respond(
            command =>
            {
                // Read while the command runs: the config is gone once it has.
                npmrc = command.Arguments[^1];
                config = File.ReadAllText(npmrc);
                return true;
            },
            new CommandResult(0, "[]", ""));

        await Npm().PublishedVersions(Registry.WithToken("s3cret"), "@lab/ui", Ct);

        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments[^2].ShouldBe("--userconfig");
        command.Arguments.ShouldNotContain(argument => argument.Contains("s3cret", StringComparison.Ordinal));
        command.EnvironmentVariables.Values.ShouldBe(["s3cret"]);
        var variable = command.EnvironmentVariables.Keys.ShouldHaveSingleItem();
        config.ShouldBe($"//code.example.dev/api/packages/owner/npm/:_authToken=${{{variable}}}\n");
        File.Exists(npmrc).ShouldBeFalse();
    }

    [Fact]
    public async Task Pack_PacksIntoTheDestination_WithoutItsScripts_AndSaysWhatItPacked()
    {
        var destination = new MemoryDirectory("/artifacts");
        _commands.Respond(
            command => command.Arguments.Contains("pack"),
            new CommandResult(0, """[{ "name": "@lab/ui", "version": "1.0.4", "filename": "lab-ui-1.0.4.tgz" }]""", ""));

        var package = await Npm().Pack(Project, destination, Ct);

        package.ShouldSatisfyAllConditions(
            () => package.Name.ShouldBe("@lab/ui"),
            () => package.Version.ShouldBe("1.0.4"),
            () => package.Tarball.AbsolutePath.ShouldBe("/artifacts/lab-ui-1.0.4.tgz"));
        destination.Created.ShouldBeTrue();
        _commands.Executed.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            command => command.Arguments.ShouldBe(["pack", "--json", "--ignore-scripts", "--pack-destination", "/artifacts"]),
            command => command.WorkingDirectory.ShouldBe("ui"),
            command => command.Effect.ShouldBe(CommandEffect.None));
    }

    [Fact]
    public async Task Publish_PublishesTheTarball_ToTheRegistry_AsAChange()
    {
        var tarball = new MemoryDirectory("/artifacts").File("lab-ui-1.0.4.tgz");

        await Npm().Publish(Registry.WithToken("s3cret"), new NpmPackage("@lab/ui", "1.0.4", tarball), Ct);

        _commands.Executed.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            command => command.Arguments[..5].ShouldBe(["publish", "/artifacts/lab-ui-1.0.4.tgz", "--registry", Url, $"--@lab:registry={Url}"]),
            command => command.Effect.ShouldBe(CommandEffect.Change),
            command => command.ThrowsOnError.ShouldBeTrue());
    }

    [Fact]
    public void ARegistry_PrintsItsUrlAlone()
    {
        Registry.WithToken("s3cret").ToString().ShouldBe(Url);
        new NpmRegistry("https://registry.example.org").NerfDart.ShouldBe("//registry.example.org/");
    }
}
