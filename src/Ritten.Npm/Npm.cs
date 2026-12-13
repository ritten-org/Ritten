using System.Text.Json.Nodes;
using Ritten.Commands;
using Ritten.Contracts.FileSystem;

namespace Ritten.Npm;

/// <summary>
/// Runs <c>npm</c> in the project's directory.
/// </summary>
/// <param name="commands">The command runner.</param>
internal sealed class Npm(ICommandRunner commands) : INpm
{
    // npm expands a variable named in an npmrc, so the token reaches it through the environment alone: never as an
    // argument, which any process can list, nor written to a file.
    private static readonly EnvironmentVariableName TokenVariable = EnvironmentVariableName.From("RITTEN_NPM_REGISTRY_TOKEN");

    /// <inheritdoc />
    public Task<CommandResult> RunCommand(Func<Command, Command> configure, CancellationToken ct = default) =>
        commands.Run(configure(Command.Create("npm")), ct);

    /// <inheritdoc />
    public async Task Install(NpmProject project, EnvironmentVariables? environment = null, CancellationToken ct = default)
    {
        // Nothing to report about the advisories and the funding while installing.
        var install = Command.Create("npm").WithArguments("ci", "--no-audit", "--no-fund").WithEffect(CommandEffect.None);
        if (environment is not null)
        {
            install = install.WithEnvironmentVariables(environment);
        }

        await commands.Run(In(project, install).ThrowOnError(), ct);
    }

    /// <inheritdoc />
    public async Task<NpmScriptResult> Run(NpmProject project, string script, CancellationToken ct = default)
    {
        var result = await commands.Run(In(project, Command.Create("npm").WithArguments("run", script).WithEffect(CommandEffect.None)), ct);
        return new NpmScriptResult(!result.IsError, string.Join('\n', new[] { result.StandardOutput, result.StandardError }.Where(text => text.Length > 0)));
    }

    /// <inheritdoc />
    public async Task<NpmManifest> ReadManifest(NpmProject project, CancellationToken ct = default)
    {
        var result = await commands.Run(In(project, Command.Create("npm")
            .WithArguments("pkg", "get", "name", "version", "--json")
            .WithEffect(CommandEffect.None)
            .QuietOutput()
            .ThrowOnError()), ct);

        // Asked for two fields, npm answers with an object holding those the manifest has.
        var manifest = JsonNode.Parse(result.StandardOutput) as JsonObject;
        return manifest?["name"]?.GetValue<string>() is { Length: > 0 } name && manifest["version"]?.GetValue<string>() is { Length: > 0 } version
            ? new NpmManifest(name, version)
            : throw new InvalidOperationException($"The package.json in {project.Directory ?? "the working directory"} names no package and version.");
    }

    /// <inheritdoc />
    public async Task SetVersion(NpmProject project, string version, CancellationToken ct = default) =>
        await commands.Run(In(project, Command.Create("npm")
            .WithArguments("version", version, "--no-git-tag-version", "--allow-same-version", "--ignore-scripts")
            .Describe($"set the version to {version}")
            .ThrowOnError()), ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> PublishedVersions(NpmRegistry registry, string package, CancellationToken ct = default)
    {
        // npm answers from its cache when it read the registry lately, and a release decides from this answer whether
        // to publish: it asks the registry again.
        var result = await For(registry, package, Command.Create("npm")
            .WithArguments("view", package, "versions", "--json", "--prefer-online")
            .WithEffect(CommandEffect.None)
            .QuietOutput()
            .Describe($"read {package}'s versions on {registry.Url}"), ct);

        return Versions(result, registry, package);
    }

    /// <summary>
    /// The versions <c>npm view --json</c> answered with: a list, one version alone when there is just one, or an
    /// error, which is no versions when it is that there is no such package.
    /// </summary>
    internal static IReadOnlyList<string> Versions(CommandResult result, NpmRegistry registry, string package)
    {
        var answer = result.StandardOutput.Length > 0 ? JsonNode.Parse(result.StandardOutput) : null;
        if (!result.IsError)
        {
            return answer switch
            {
                JsonArray versions => [.. versions.Select(version => version?.GetValue<string>()).OfType<string>()],
                JsonValue version => [version.GetValue<string>()],
                _ => throw new InvalidOperationException($"npm said nothing of {package}'s versions on {registry.Url}."),
            };
        }

        var error = (answer as JsonObject)?["error"] as JsonObject;
        if (error?["code"]?.GetValue<string>() == "E404")
        {
            return [];
        }

        var why = error?["summary"]?.GetValue<string>() ?? result.StandardError.Trim();
        throw new InvalidOperationException($"npm could not read {package}'s versions on {registry.Url}: {why}");
    }

    /// <inheritdoc />
    public async Task<NpmPackage> Pack(NpmProject project, IDirectory destination, CancellationToken ct = default)
    {
        destination.Create();

        // Lifecycle scripts write to the same output as the JSON answer, and the build has run already.
        var result = await commands.Run(In(project, Command.Create("npm")
            .WithArguments("pack", "--json", "--ignore-scripts", "--pack-destination", destination.AbsolutePath)
            .WithEffect(CommandEffect.None)
            .QuietOutput()
            .ThrowOnError()), ct);

        return JsonNode.Parse(result.StandardOutput) is JsonArray { Count: 1 } list
               && list[0] is JsonObject packed
               && packed["name"]?.GetValue<string>() is { } name
               && packed["version"]?.GetValue<string>() is { } version
               && packed["filename"]?.GetValue<string>() is { } file
            ? new NpmPackage(name, version, destination.GetFile(file))
            : throw new InvalidOperationException($"npm pack did not say what it packed: {result.StandardOutput.Trim()}");
    }

    /// <inheritdoc />
    public async Task Publish(NpmRegistry registry, NpmPackage package, CancellationToken ct = default) =>
        await For(registry, package.Name, Command.Create("npm")
            .WithArguments("publish", package.Tarball.AbsolutePath)
            .Describe($"publish {package.Name} {package.Version} to {registry.Url}")
            .ThrowOnError(), ct);

    /// <summary>
    /// Runs the command against the registry, and only it: an npmrc mapping the package's scope elsewhere is
    /// overruled, and the registry's token, when it has one, is sent to it alone.
    /// </summary>
    private async Task<CommandResult> For(NpmRegistry registry, string package, Command command, CancellationToken ct)
    {
        command = command.AndArguments("--registry", registry.Url);
        if (package.StartsWith('@') && package.IndexOf('/', StringComparison.Ordinal) is > 1 and var slash)
        {
            command = command.AndArguments($"--{package[..slash]}:registry={registry.Url}");
        }

        if (registry.Token is not { } token)
        {
            return await commands.Run(command, ct);
        }

        // A user config of the command's own, in place of the person's, holding the token's name and not its value.
        var config = Directory.CreateTempSubdirectory("ritten-npm-");
        try
        {
            var npmrc = Path.Combine(config.FullName, "npmrc");
            await File.WriteAllTextAsync(npmrc, $"{registry.NerfDart}:_authToken=${{{TokenVariable}}}\n", ct);
            return await commands.Run(command.AndArguments("--userconfig", npmrc).AndEnvironmentVariable(TokenVariable, token), ct);
        }
        finally
        {
            config.Delete(recursive: true);
        }
    }

    private static Command In(NpmProject project, Command command) =>
        project.Directory is { Length: > 0 } directory ? command.InDirectory(directory) : command;
}
