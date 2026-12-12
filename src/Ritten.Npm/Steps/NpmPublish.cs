using Ritten.Contracts;
using Ritten.Reporting;

namespace Ritten.Npm.Steps;

/// <summary>
/// Publishes the packed package to the registry.
/// </summary>
/// <param name="log">The workflow log.</param>
/// <param name="npm">The npm client.</param>
/// <param name="report">The build report.</param>
[Step("npm publish", StepKind.Publish)]
public class NpmPublish(IWorkflowLog log, INpm npm, IWorkflowReport report)
{
    /// <summary>
    /// Publishes the package, unless the registry holds its version already.
    /// </summary>
    /// <param name="registry">The registry, with its token (see <see cref="NpmAuthenticate"/>).</param>
    /// <param name="package">The packed package (see <see cref="NpmPack"/>).</param>
    /// <param name="publication">Whether the version is on the registry (see <see cref="NpmRead"/>).</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    public async Task<StepResult> Run(NpmRegistry registry, NpmPackage package, NpmPublication publication, CancellationToken cancellationToken = default)
    {
        // Sanity check that we're publishing the right thing.
        if (package.Name != publication.Name || package.Version != publication.Version)
        {
            return StepResult.Failed(
                $"Packed {package.Name} {package.Version}, but read {publication.Name} {publication.Version} from the project before it was built.");
        }

        if (publication.Published)
        {
            log.Skipped($"{package.Name} {package.Version} is already on {registry.Url}.");
            return StepResult.Successful;
        }

        await npm.Publish(registry, package, cancellationToken);
        report.Section(SectionName.Release).Success($"Published **{package.Name} {package.Version}** to {registry.Url}.");
        return StepResult.Successful;
    }
}
