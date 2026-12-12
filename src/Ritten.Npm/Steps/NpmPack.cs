using Ritten.Contracts;
using Ritten.Contracts.FileSystem;
using Ritten.Reporting;

namespace Ritten.Npm.Steps;

/// <summary>
/// Packs the project into the artifacts directory.
/// </summary>
/// <param name="log">The workflow log.</param>
/// <param name="fileSystem">The file system.</param>
/// <param name="npm">The npm client.</param>
[Step("npm pack", StepKind.Work)]
public class NpmPack(IWorkflowLog log, IFileSystem fileSystem, INpm npm)
{
    /// <summary>
    /// Packs the project..
    /// </summary>
    /// <param name="project">The project being published.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    public async Task<StepResult<NpmPackage>> Run(NpmProject project, CancellationToken cancellationToken = default)
    {
        var package = await npm.Pack(project, fileSystem.Artifacts, cancellationToken);
        log.Detail($"Packed {package.Name} {package.Version}.");
        return package;
    }
}
