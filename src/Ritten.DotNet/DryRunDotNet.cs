using NuGet.Versioning;
using Ritten.Commands;
using Ritten.Contracts.FileSystem;
using Ritten.Reporting;
using Wolfe.Toolbox.Results;

namespace Ritten.DotNet;

/// <summary>
/// Reports <c>dotnet</c> commands that would affect the environment instead of running them.
/// </summary>
internal class DryRunDotNet(IWorkflowLog log, IDotNet inner) : IDotNet
{
    public Task<CommandResult> RunCommand(Func<Command, Command> configure, CancellationToken ct = default) =>
        inner.RunCommand(configure, ct);

    /// <inheritdoc />
    public Task<Result<Project>> ReadProject(IFile file, CancellationToken ct = default) =>
        inner.ReadProject(file, ct);

    /// <inheritdoc />
    public Task<RestoreResult> Restore(RestoreArgs args, CancellationToken ct = default) =>
        inner.Restore(args, ct);

    /// <inheritdoc />
    public Task<BuildResult> Build(BuildArgs args, CancellationToken ct = default) =>
        inner.Build(args, ct);

    /// <inheritdoc />
    public Task<PackResult> Pack(PackArgs args, CancellationToken ct = default) =>
        inner.Pack(args, ct);

    /// <inheritdoc />
    public Task<TestResult> Test(TestArgs args, CancellationToken ct = default) =>
        inner.Test(args, ct);

    /// <inheritdoc />
    public Task<FormatResult> Format(FormatArgs args, CancellationToken ct = default) =>
        // Verifying changes nothing, so it passes through; formatting becomes verifying, which
        // names the same files without rewriting one. The step narrates which run it got.
        inner.Format(args with { VerifyNoChanges = true }, ct);

    /// <inheritdoc />
    public Task<Result<IReadOnlyList<string>>> SetVersion(SetVersionArgs args, CancellationToken ct = default)
    {
        log.Skipped($"Would set the version to {args.Version}.");
        IReadOnlyList<string> written = [];
        return Task.FromResult<Result<IReadOnlyList<string>>>(written);
    }

    /// <inheritdoc />
    public Task<TestRun> ReadTestResults(IFile file, CancellationToken ct = default) =>
        inner.ReadTestResults(file, ct);

    /// <inheritdoc />
    public IReadOnlyList<DotNetDiagnostic> ParseDiagnostics(string buildOutput) =>
        inner.ParseDiagnostics(buildOutput);

    /// <inheritdoc />
    public Task<NuGetVersion?> InstalledToolVersion(string packageId, ToolScope scope, CancellationToken ct = default) =>
        inner.InstalledToolVersion(packageId, scope, ct);

    /// <inheritdoc />
    public Task ToolInstall(ToolInstallArgs args, CancellationToken ct = default) =>
        inner.ToolInstall(args, ct);

    public Task ToolUpdate(ToolInstallArgs args, CancellationToken ct = default) =>
        inner.ToolUpdate(args, ct);

    public Task ToolUninstall(string packageId, ToolScope scope, CancellationToken ct = default) =>
        inner.ToolUninstall(packageId, scope, ct);

    public Task CreateToolManifest(IDirectory directory, CancellationToken ct = default) =>
        inner.CreateToolManifest(directory, ct);
}
