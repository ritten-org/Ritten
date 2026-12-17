using Ritten.Commands;
using Ritten.Docker;
using Ritten.Engine.FileSystem;
using Ritten.Tests.Support;

namespace Ritten.Tests.Docker;

public class DockerClientTests
{
    private readonly FakeCommandRunner _commands = new();
    private readonly DockerClient _docker;

    public DockerClientTests() => _docker = new DockerClient(_commands);

    [Fact]
    public async Task Build_TagsTheContextDirectory()
    {
        await _docker.Build(new PhysicalDirectory("/src/tool"), "org/tool:1.0", ct: TestContext.Current.CancellationToken);

        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Path.ShouldBe("docker");
        command.Arguments.ShouldBe(["build", "--tag", "org/tool:1.0", Path.GetFullPath("/src/tool")]);
    }

    [Fact]
    public async Task Build_NamesThePlatformWhenGivenOne()
    {
        await _docker.Build(new PhysicalDirectory("/src/tool"), "org/tool:1.0", "linux/amd64", TestContext.Current.CancellationToken);

        _commands.Executed.ShouldHaveSingleItem().Arguments.ShouldContain("--platform");
        _commands.Executed.Single().Arguments.ShouldContain("linux/amd64");
    }

    [Fact]
    public async Task ComposeValidate_SaysNothingWhenTheFileIsGood()
    {
        var error = await _docker.ComposeValidate(new PhysicalDirectory("/src/stack"), ct: TestContext.Current.CancellationToken);

        error.ShouldBeNull();
        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe(["compose", "--project-directory", Path.GetFullPath("/src/stack"), "config", "--quiet"]);
        // What compose objected to is the answer here, so a bad file must come back rather than throw.
        command.ThrowsOnError.ShouldBeFalse();
    }

    [Fact]
    public async Task ComposeValidate_HandsBackWhatComposeObjectedTo()
    {
        _commands.Respond(c => c.Arguments.Contains("config"), new CommandResult(1, "", "services.web.ports: invalid\n"));

        var error = await _docker.ComposeValidate(new PhysicalDirectory("/src/stack"), ct: TestContext.Current.CancellationToken);

        error.ShouldBe("services.web.ports: invalid");
    }

    [Fact]
    public async Task ComposeValidate_FallsBackToStandardOutputWhenComposeSaysNothingOnError()
    {
        _commands.Respond(c => c.Arguments.Contains("config"), new CommandResult(1, "no configuration file provided\n", ""));

        var error = await _docker.ComposeValidate(new PhysicalDirectory("/src/stack"), ct: TestContext.Current.CancellationToken);

        error.ShouldBe("no configuration file provided");
    }

    [Fact]
    public async Task Login_HandsThePasswordOverStandardInput()
    {
        await _docker.Login("registry.example.com", "AWS", "s3cret", TestContext.Current.CancellationToken);

        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe(["login", "--username", "AWS", "--password-stdin", "registry.example.com"]);
        command.StandardInput.ShouldBe("s3cret");
    }

    [Fact]
    public async Task Run_KeepsEnvironmentValuesOffTheCommandLine()
    {
        var run = new ContainerRun("org/tool:1.0", ["upload", "/takeout"])
        {
            Mounts = [new BindMount(new PhysicalDirectory("/data/takeout"), "/takeout", ReadOnly: true)],
            Environment = EnvironmentVariables.From(new Dictionary<string, string> { ["API_KEY"] = "s3cret" }),
            Network = "lab"
        };

        await _docker.Run(run, TestContext.Current.CancellationToken);

        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe([
            "run", "--rm", "--network", "lab",
            "--volume", $"{Path.GetFullPath("/data/takeout")}:/takeout:ro",
            "--env", "API_KEY",
            "org/tool:1.0", "upload", "/takeout"
        ]);
        command.EnvironmentVariables[EnvironmentVariableName.From("API_KEY")].ShouldBe("s3cret");
    }

    [Fact]
    public async Task Run_RunsAsTheUserGiven_ThroughTheEntrypointGiven()
    {
        var run = new ContainerRun("org/tool:1.0", ["-R", "1000:1000", "/state"]) { User = "0:0", Entrypoint = "chown" };

        await _docker.Run(run, TestContext.Current.CancellationToken);

        _commands.Executed.ShouldHaveSingleItem().Arguments.ShouldBe(["run", "--rm", "--user", "0:0", "--entrypoint", "chown", "org/tool:1.0", "-R", "1000:1000", "/state"]);
    }

    [Fact]
    public async Task ComposeUp_ConvergesFromTheProjectWithTheEnvironmentGiven()
    {
        await _docker.ComposeUp(new PhysicalDirectory("/srv/stack"), EnvironmentVariables.From(new Dictionary<string, string> { ["DB_PASSWORD"] = "pg" }), TestContext.Current.CancellationToken);

        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe(["compose", "--project-directory", Path.GetFullPath("/srv/stack"), "up", "-d", "--remove-orphans"]);
        command.EnvironmentVariables[EnvironmentVariableName.From("DB_PASSWORD")].ShouldBe("pg");
    }

    [Fact]
    public async Task ComposeDown_LeavesVolumesAlone()
    {
        await _docker.ComposeDown(new PhysicalDirectory("/srv/stack"), TestContext.Current.CancellationToken);

        _commands.Executed.ShouldHaveSingleItem().Arguments.ShouldBe(["compose", "--project-directory", Path.GetFullPath("/srv/stack"), "down"]);
    }

    [Fact]
    public async Task Tag_And_Push_SpellTheirVerbs()
    {
        await _docker.Tag("org/tool:1.0", "org/tool:latest", TestContext.Current.CancellationToken);
        await _docker.Push("org/tool:latest", TestContext.Current.CancellationToken);

        _commands.Executed[0].Arguments.ShouldBe(["tag", "org/tool:1.0", "org/tool:latest"]);
        _commands.Executed[1].Arguments.ShouldBe(["push", "org/tool:latest"]);
    }

    [Fact]
    public async Task ComposeStop_And_ComposeStart_LeaveContainersInPlace()
    {
        await _docker.ComposeStop(new PhysicalDirectory("/srv/stack"), TestContext.Current.CancellationToken);
        await _docker.ComposeStart(new PhysicalDirectory("/srv/stack"), TestContext.Current.CancellationToken);

        _commands.Executed[0].Arguments.ShouldBe(["compose", "--project-directory", Path.GetFullPath("/srv/stack"), "stop"]);
        _commands.Executed[1].Arguments.ShouldBe(["compose", "--project-directory", Path.GetFullPath("/srv/stack"), "start"]);
    }

    [Fact]
    public async Task ComposeImages_ReadsEachImageOnce()
    {
        _commands.Respond(c => c.Arguments.Contains("images"), new CommandResult(0, "70739f85ad2e\n1a08d8dfc2b5\n70739f85ad2e\n", ""));

        var images = await _docker.ComposeImages(new PhysicalDirectory("/src/stack"), ct: TestContext.Current.CancellationToken);

        images.ShouldBe(["70739f85ad2e", "1a08d8dfc2b5"]);
        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe(["compose", "--project-directory", Path.GetFullPath("/src/stack"), "images", "--quiet"]);
        command.ThrowsOnError.ShouldBeTrue();
    }

    [Fact]
    public async Task ComposeImages_ReadsNoneForAStackWithNoContainers()
    {
        var images = await _docker.ComposeImages(new PhysicalDirectory("/src/stack"), ct: TestContext.Current.CancellationToken);

        images.ShouldBeEmpty();
    }

    [Fact]
    public async Task RemoveImage_NeverForcesTheRemoval()
    {
        var kept = await _docker.RemoveImage("1a08d8dfc2b5", TestContext.Current.CancellationToken);

        kept.ShouldBeNull();
        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe(["image", "rm", "1a08d8dfc2b5"]);
        // The daemon refusing an image something still needs is what keeps it, so the refusal must come back rather than throw.
        command.ThrowsOnError.ShouldBeFalse();
    }

    [Fact]
    public async Task RemoveImage_HandsBackWhyTheDaemonKeptIt()
    {
        _commands.Respond(c => c.Arguments.Contains("rm"),
            new CommandResult(1, "", "Error response from daemon: conflict: unable to delete 1a08d8dfc2b5 (must be forced) - image is being used by stopped container ff06041e0c59\n"));

        var kept = await _docker.RemoveImage("1a08d8dfc2b5", TestContext.Current.CancellationToken);

        kept.ShouldBe("Error response from daemon: conflict: unable to delete 1a08d8dfc2b5 (must be forced) - image is being used by stopped container ff06041e0c59");
    }

    [Fact]
    public async Task Inspect_ReadsTheImageAndWhetherItRuns()
    {
        _commands.Respond(c => c.Arguments.Contains("inspect"), new CommandResult(0, "jellyfin/jellyfin:12.0 false\n", ""));

        var state = await _docker.Inspect("jellyfin", TestContext.Current.CancellationToken);

        state.ShouldBe(new ContainerState("jellyfin/jellyfin:12.0", false));
        _commands.Executed.ShouldHaveSingleItem().Arguments.ShouldBe(["inspect", "--format", "{{.Config.Image}} {{.State.Running}}", "jellyfin"]);
    }

    [Fact]
    public async Task Inspect_RefusesOutputItCannotRead()
    {
        _commands.Respond(c => c.Arguments.Contains("inspect"), new CommandResult(0, "\n", ""));

        await Should.ThrowAsync<CommandFailedException>(() => _docker.Inspect("jellyfin", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Inspect_AnswersNullForNoSuchContainer()
    {
        _commands.Respond(c => c.Arguments.Contains("inspect"), new CommandResult(1, "", "Error: no such object: jellyfin\n"));

        (await _docker.Inspect("jellyfin", TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task Inspect_FailsWhenTheDaemonCannotAnswer()
    {
        _commands.Respond(c => c.Arguments.Contains("inspect"), new CommandResult(1, "", "Cannot connect to the Docker daemon.\n"));

        await Should.ThrowAsync<CommandFailedException>(() => _docker.Inspect("jellyfin", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ListPorts_ReadsEachAddressAndTheHostsPort()
    {
        _commands.Respond(c => c.Arguments.Contains("port"), new CommandResult(0, "127.0.0.1:32768\n172.17.0.1:32768\n[::1]:32769\n", ""));

        var ports = await _docker.ListPorts("config-server", 8099, TestContext.Current.CancellationToken);

        ports.ShouldBe([new PublishedPort("127.0.0.1", 32768), new PublishedPort("172.17.0.1", 32768), new PublishedPort("::1", 32769)]);
        _commands.Executed.ShouldHaveSingleItem().Arguments.ShouldBe(["port", "config-server", "8099/tcp"]);
    }

    [Fact]
    public async Task ListPorts_AnswersNoneForAPortNotPublished()
    {
        _commands.Respond(c => c.Arguments.Contains("port"), new CommandResult(1, "", "no public port '8099/tcp' published for config-server\n"));

        (await _docker.ListPorts("config-server", 8099, TestContext.Current.CancellationToken)).ShouldNotBeNull().ShouldBeEmpty();
    }

    [Fact]
    public async Task ListPorts_AnswersNullForNoSuchContainer()
    {
        _commands.Respond(c => c.Arguments.Contains("port"), new CommandResult(1, "", "Error response from daemon: No such container: config-server\n"));

        (await _docker.ListPorts("config-server", 8099, TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task ListPorts_FailsWhenTheDaemonCannotAnswer()
    {
        _commands.Respond(c => c.Arguments.Contains("port"), new CommandResult(1, "", "Cannot connect to the Docker daemon.\n"));

        await Should.ThrowAsync<CommandFailedException>(() => _docker.ListPorts("config-server", 8099, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ListPorts_RefusesOutputItCannotRead()
    {
        _commands.Respond(c => c.Arguments.Contains("port"), new CommandResult(0, "8099/tcp -> nowhere\n", ""));

        await Should.ThrowAsync<CommandFailedException>(() => _docker.ListPorts("config-server", 8099, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ComposeConfig_ReturnsTheResolvedProject()
    {
        // As compose prints it: ports' published values are strings, a range among them, and keys the model doesn't
        // hold are ignored.
        const string json = """
            {
              "name": "stack",
              "services": {
                "web": {
                  "image": "nginx",
                  "container_name": "web-1",
                  "labels": { "lab.area": "media" },
                  "environment": { "TOKEN": "x", "UNSET": null },
                  "ports": [
                    { "mode": "ingress", "target": 80, "published": "8080", "protocol": "tcp" },
                    { "mode": "ingress", "target": 9000, "published": "9000-9001", "host_ip": "127.0.0.1" }
                  ],
                  "networks": { "default": null },
                  "volumes": [
                    { "type": "bind", "source": "/home/lab/Docker/web", "target": "/data", "bind": {} },
                    { "type": "bind", "source": "/srv/stack/conf.yaml", "target": "/etc/conf.yaml", "read_only": true, "bind": {} },
                    { "type": "volume", "source": "cache", "target": "/cache", "volume": {} },
                    { "type": "tmpfs", "target": "/tmp" }
                  ]
                },
                "db": { "image": "postgres", "network_mode": "service:web" }
              },
              "networks": { "default": { "name": "stack_default" } }
            }
            """;
        _commands.Respond(c => c.Arguments.Contains("config"), new CommandResult(0, json, ""));

        var project = await _docker.ComposeConfig(new PhysicalDirectory("/srv/stack"), EnvironmentVariables.From(new Dictionary<string, string> { ["TOKEN"] = "x" }),
            TestContext.Current.CancellationToken);

        var services = project.Value.ShouldNotBeNull().Services;
        services.Select(service => service.Name).ShouldBe(["db", "web"]);
        services[0].NetworkMode.ShouldBe("service:web");
        services[0].Ports.ShouldBeEmpty();
        services[0].Volumes.ShouldBeEmpty();
        var web = services[1];
        web.ContainerName.ShouldBe("web-1");
        web.Labels.ShouldBe(new Dictionary<string, string> { ["lab.area"] = "media" });
        web.Environment.ShouldBe(new Dictionary<string, string?> { ["TOKEN"] = "x", ["UNSET"] = null });
        web.Ports.ShouldBe([new ComposePort(80, 8080, null, "tcp"), new ComposePort(9000, null, "127.0.0.1", "tcp")]);
        web.Volumes.ShouldBe([
            new ComposeVolume("bind", "/home/lab/Docker/web", "/data"),
            new ComposeVolume("bind", "/srv/stack/conf.yaml", "/etc/conf.yaml", ReadOnly: true),
            new ComposeVolume("volume", "cache", "/cache"),
            new ComposeVolume("tmpfs", null, "/tmp")
        ]);
        web.Volumes.Count(volume => volume.IsBind).ShouldBe(2);

        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe(["compose", "--project-directory", Path.GetFullPath("/srv/stack"), "config", "--format", "json"]);
        command.EnvironmentVariables[EnvironmentVariableName.From("TOKEN")].ShouldBe("x");
    }

    [Fact]
    public async Task ComposeConfig_RefusesOutputThatIsNotAProject()
    {
        _commands.Respond(c => c.Arguments.Contains("config"), new CommandResult(0, "name: stack\n", ""));

        var project = await _docker.ComposeConfig(new PhysicalDirectory("/srv/stack"), ct: TestContext.Current.CancellationToken);

        project.Errors.ShouldNotBeNull().ShouldHaveSingleItem().Message.ShouldStartWith("compose printed something other than a project");
    }

    [Fact]
    public async Task ComposeConfig_ReturnsWhatComposeObjectedTo()
    {
        _commands.Respond(c => c.Arguments.Contains("config"), new CommandResult(1, "", "services.web.image must be a string\n"));

        var project = await _docker.ComposeConfig(new PhysicalDirectory("/srv/stack"), ct: TestContext.Current.CancellationToken);

        project.Errors.ShouldNotBeNull().ShouldHaveSingleItem().Message.ShouldBe("services.web.image must be a string");
    }

    [Fact]
    public async Task Exec_RunsInTheContainer_AsTheUser_ReadingItsInput()
    {
        await _docker.Exec(new ContainerExec("forgejo", ["forgejo", "actions", "register", "--secret-stdin"]) { User = "git", Input = "secret" },
            TestContext.Current.CancellationToken);

        var command = _commands.Executed.ShouldHaveSingleItem();
        command.Arguments.ShouldBe(["exec", "-i", "-u", "git", "forgejo", "forgejo", "actions", "register", "--secret-stdin"]);
        command.StandardInput.ShouldBe("secret");
        command.ThrowsOnError.ShouldBeTrue();
    }

    [Fact]
    public async Task Exec_WithoutInput_LeavesStandardInputClosed()
    {
        await _docker.Exec(new ContainerExec("caddy", ["caddy", "reload"]), TestContext.Current.CancellationToken);

        _commands.Executed.ShouldHaveSingleItem().Arguments.ShouldBe(["exec", "caddy", "caddy", "reload"]);
    }

    [Fact]
    public async Task Exec_ReturnsWhatItPrinted()
    {
        _commands.Respond(c => c.Arguments.Contains("exec"), new CommandResult(0, "Current cluster layout version: 3\n", ""));

        var result = await _docker.Exec(new ContainerExec("garage", ["/garage", "layout", "show"]) { IsReadOnly = true },
            TestContext.Current.CancellationToken);

        result.StandardOutput.ShouldBe("Current cluster layout version: 3\n");
        _commands.Executed.ShouldHaveSingleItem().OutputQuieted.ShouldBeTrue();
    }
}
