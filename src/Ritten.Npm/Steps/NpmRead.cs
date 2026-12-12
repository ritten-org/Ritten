using Ritten.Contracts;
using Ritten.Reporting;

namespace Ritten.Npm.Steps;

/// <summary>
/// Checks whether the package version has already been published.
/// </summary>
/// <param name="log">The workflow log.</param>
/// <param name="npm">The npm client.</param>
[Step("npm read", StepKind.Work)]
public class NpmRead(IWorkflowLog log, INpm npm)
{
    /// <summary>
    /// Reads the project's name and version, then the versions the registry holds.
    /// </summary>
    /// <param name="registry">The registry, with its token (see <see cref="NpmAuthenticate"/>).</param>
    /// <param name="project">The project being published.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    public async Task<StepResult<NpmPublication>> Run(NpmRegistry registry, NpmProject project, CancellationToken cancellationToken = default)
    {
        var manifest = await npm.ReadManifest(project, cancellationToken);
        var versions = await npm.PublishedVersions(registry, manifest.Name, cancellationToken);
        var published = versions.Contains(manifest.Version, StringComparer.Ordinal);

        log.Detail(published
            ? $"{manifest.Name} {manifest.Version} is on {registry.Url}."
            : versions.Count == 0
                ? $"{manifest.Name} {manifest.Version} would be the first version of it on {registry.Url}."
                : $"{manifest.Name} {manifest.Version} is not on {registry.Url} yet.");

        return new NpmPublication(manifest.Name, manifest.Version, published);
    }
}
