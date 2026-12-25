using Ritten.Commands;
using Ritten.Contracts.FileSystem;
using Wolfe.Toolbox.Results;

namespace Ritten.Docker;

internal sealed class DockerClient(ICommandRunner commands) : IDocker
{
    /// <inheritdoc />
    public Task<CommandResult> RunCommand(Func<Command, Command> configure, CancellationToken ct = default) =>
        commands.Run(configure(Command.Create("docker")), ct);

    public async Task Build(IDirectory context, string tag, string? platform = null, CancellationToken ct = default)
    {
        var command = Command.Create("docker").WithArguments("build", "--tag", tag).WithEffect(CommandEffect.None);
        if (platform is not null)
        {
            command = command.AndArguments("--platform", platform);
        }

        await commands.Run(command.AndArguments(context.AbsolutePath).ThrowOnError(), ct);
    }

    public async Task Tag(string source, string target, CancellationToken ct = default) =>
        await commands.Run(Command.Create("docker").WithArguments("tag", source, target).WithEffect(CommandEffect.None).ThrowOnError(), ct);

    public async Task Push(string image, CancellationToken ct = default) =>
        await commands.Run(Command.Create("docker").WithArguments("push", image).Describe($"push {image}").ThrowOnError(), ct);

    public async Task Login(string registry, string username, string password, CancellationToken ct = default) =>
        await commands.Run(
            Command.Create("docker")
                .WithArguments("login", "--username", username, "--password-stdin", registry)
                .WithInput(password)
                .WithEffect(CommandEffect.None)
                .ThrowOnError(),
            ct);

    public async Task Run(ContainerRun run, CancellationToken ct = default)
    {
        var arguments = new List<string> { "run", "--rm" };
        if (run.User is { } user)
        {
            arguments.AddRange(["--user", user]);
        }

        if (run.Entrypoint is { } entrypoint)
        {
            arguments.AddRange(["--entrypoint", entrypoint]);
        }

        if (run.Network is { } network)
        {
            arguments.AddRange(["--network", network]);
        }

        foreach (var mount in run.Mounts)
        {
            arguments.AddRange(["--volume", $"{mount.Host.AbsolutePath}:{mount.Container}{(mount.ReadOnly ? ":ro" : "")}"]);
        }

        // A name alone tells docker to copy the value from its own environment, which is where
        // WithEnvironmentVariables puts it.
        foreach (var name in run.Environment.Keys)
        {
            arguments.AddRange(["--env", name.Value]);
        }

        arguments.Add(run.Image);
        arguments.AddRange(run.Arguments);

        await commands.Run(
            Command.Create("docker").WithArguments([.. arguments]).WithEnvironmentVariables(run.Environment)
                .Describe($"run {run.Image} {string.Join(' ', run.Arguments)}").ThrowOnError(),
            ct);
    }

    public async Task ComposeUp(IDirectory project, EnvironmentVariables? environment = null, CancellationToken ct = default)
    {
        var command = Command.Create("docker")
            .WithArguments("compose", "--project-directory", project.AbsolutePath, "up", "-d", "--remove-orphans")
            .Describe($"converge the stack in {project.AbsolutePath}");
        if (environment is not null)
        {
            command = command.WithEnvironmentVariables(environment);
        }

        await commands.Run(command.ThrowOnError(), ct);
    }

    public async Task<string?> ComposeValidate(IDirectory project, EnvironmentVariables? environment = null, CancellationToken ct = default)
    {
        var command = Command.Create("docker")
            .WithArguments("compose", "--project-directory", project.AbsolutePath, "config", "--quiet")
            .WithEffect(CommandEffect.None)
            .QuietOutput();
        if (environment is not null)
        {
            command = command.WithEnvironmentVariables(environment);
        }

        // Deliberately not ThrowOnError: what compose objected to is the answer, not a failure.
        var result = await commands.Run(command, ct);
        return result.IsSuccess ? null : Objection(result);
    }

    public async Task<Result<ComposeProject>> ComposeConfig(IDirectory project, EnvironmentVariables? environment = null,
        CancellationToken ct = default)
    {
        var command = Command.Create("docker")
            .WithArguments("compose", "--project-directory", project.AbsolutePath, "config", "--format", "json")
            .WithEffect(CommandEffect.None)
            .QuietOutput();
        if (environment is not null)
        {
            command = command.WithEnvironmentVariables(environment);
        }

        // As with validating: a file compose cannot read is an answer the caller reports, not a failure here.
        var result = await commands.Run(command, ct);
        if (!result.IsSuccess)
        {
            return Error.Failure(Objection(result));
        }

        return ComposeProject.Parse(result.StandardOutput);
    }

    private static string Objection(CommandResult result) =>
        result.StandardError.Trim() is { Length: > 0 } error ? error : result.StandardOutput.Trim();

    public async Task ComposeDown(IDirectory project, CancellationToken ct = default) =>
        await commands.Run(
            Command.Create("docker").WithArguments("compose", "--project-directory", project.AbsolutePath, "down")
                .Describe($"take down the stack in {project.AbsolutePath}").ThrowOnError(),
            ct);

    public async Task ComposeStop(IDirectory project, CancellationToken ct = default) =>
        await commands.Run(
            Command.Create("docker").WithArguments("compose", "--project-directory", project.AbsolutePath, "stop")
                .Describe($"stop the stack in {project.AbsolutePath}").ThrowOnError(),
            ct);

    public async Task ComposeStart(IDirectory project, CancellationToken ct = default) =>
        await commands.Run(
            Command.Create("docker").WithArguments("compose", "--project-directory", project.AbsolutePath, "start")
                .Describe($"start the stack in {project.AbsolutePath}").ThrowOnError(),
            ct);

    public async Task<IReadOnlyList<string>> ComposeImages(IDirectory project, EnvironmentVariables? environment = null,
        CancellationToken ct = default)
    {
        var command = Command.Create("docker")
            .WithArguments("compose", "--project-directory", project.AbsolutePath, "images", "--quiet")
            .WithEffect(CommandEffect.None)
            .QuietOutput()
            .ThrowOnError();
        if (environment is not null)
        {
            command = command.WithEnvironmentVariables(environment);
        }

        var result = await commands.Run(command, ct);
        return [.. result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal)];
    }

    public async Task<string?> RemoveImage(string image, CancellationToken ct = default)
    {
        // Deliberately neither forced nor ThrowOnError: the daemon refusing an image something still
        // needs is the safety this relies on, and its refusal is the answer.
        var result = await commands.Run(Command.Create("docker").WithArguments("image", "rm", image).Describe($"remove image {image}").QuietOutput(), ct);
        return result.IsSuccess ? null : Objection(result);
    }

    public async Task<ContainerState?> Inspect(string container, CancellationToken ct = default)
    {
        // One template, two facts: an image reference never contains whitespace, so the pair
        // splits cleanly.
        var result = await commands.Run(
            Command.Create("docker").WithArguments("inspect", "--format", "{{.Config.Image}} {{.State.Running}}", container).WithEffect(CommandEffect.None).QuietOutput(),
            ct);

        if (!result.IsSuccess)
        {
            return result.StandardError.Contains("no such object", StringComparison.OrdinalIgnoreCase)
                ? null
                : throw new CommandFailedException($"docker inspect {container} failed: {Objection(result)}", result);
        }
        var fields = result.StandardOutput.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 2 || !bool.TryParse(fields[1], out var running))
        {
            throw new CommandFailedException($"docker inspect returned '{result.StandardOutput.Trim()}' for {container}, not an image and a state.", result);
        }

        return new ContainerState(fields[0], running);
    }

    public async Task<IReadOnlyList<PublishedPort>?> ListPorts(string container, int port, CancellationToken ct = default)
    {
        var result = await commands.Run(
            Command.Create("docker").WithArguments("port", container, $"{port}/tcp").WithEffect(CommandEffect.None).QuietOutput(),
            ct);

        if (!result.IsSuccess)
        {
            return result.StandardError switch
            {
                var error when error.Contains("no public port", StringComparison.OrdinalIgnoreCase) => [],
                var error when error.Contains("no such container", StringComparison.OrdinalIgnoreCase) => null,
                _ => throw new CommandFailedException($"docker port {container} {port} failed: {Objection(result)}", result)
            };
        }

        // One per line, address then port: 127.0.0.1:32768, [::1]:32768.
        return [.. result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line =>
        {
            var colon = line.LastIndexOf(':');
            return colon > 0 && int.TryParse(line.AsSpan(colon + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var published)
                ? new PublishedPort(line[..colon].Trim('[', ']'), published)
                : throw new CommandFailedException($"docker port returned '{line}' for {container}, not an address and a port.", result);
        })];
    }

    public async Task<CommandResult> Exec(ContainerExec exec, CancellationToken ct = default)
    {
        // -i only with something to read: without input, an exec that waits on its standard input would hang.
        string[] input = exec.Input is null ? [] : ["-i"];
        string[] user = exec.User is { } name ? ["-u", name] : [];
        var command = Command.Create("docker").WithArguments(["exec", .. input, .. user, exec.Container, .. exec.Arguments]).ThrowOnError();
        if (exec.Input is { } text)
        {
            command = command.WithInput(text);
        }

        // A read is a probe: its output is the caller's to use, not the step's story, and a dry run runs it.
        return await commands.Run(exec.IsReadOnly
            ? command.WithEffect(CommandEffect.None).QuietOutput()
            : command.Describe($"run `{string.Join(' ', exec.Arguments)}` in {exec.Container}"), ct);
    }
}
