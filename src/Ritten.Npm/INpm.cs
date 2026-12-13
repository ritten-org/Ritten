using Ritten.Commands;
using Ritten.Contracts.FileSystem;

namespace Ritten.Npm;

/// <summary>
/// npm, in a project's directory.
/// </summary>
public interface INpm : ICommandClient
{
    /// <summary>
    /// Installs exactly what the project's lock file says, with <c>npm ci</c>; throws when it cannot.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="environment">
    /// Variables npm runs with: a registry's token, which the project's <c>.npmrc</c> names
    /// (<c>//registry.example.dev/:_authToken=${TOKEN}</c>), so it is never written anywhere.
    /// </param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    Task Install(NpmProject project, EnvironmentVariables? environment = null, CancellationToken ct = default);

    /// <summary>
    /// Runs one of the project's scripts, <c>npm run &lt;script&gt;</c>, and says how it went rather
    /// than throwing: a failing lint or test is an answer, not an error.
    /// </summary>
    Task<NpmScriptResult> Run(NpmProject project, string script, CancellationToken ct = default);

    /// <summary>
    /// Reads the package's name and version from the project's <c>package.json</c>; throws when the package does not exist.
    /// </summary>
    Task<NpmManifest> ReadManifest(NpmProject project, CancellationToken ct = default);

    /// <summary>
    /// Sets the project's version, in its <c>package.json</c> and its lock file, with no commit or tag.
    /// </summary>
    Task SetVersion(NpmProject project, string version, CancellationToken ct = default);

    /// <summary>
    /// Gets every version of the package the registry holds, none when it holds no such package; throws when the
    /// registry cannot be read.
    /// </summary>
    Task<IReadOnlyList<string>> PublishedVersions(NpmRegistry registry, string package, CancellationToken ct = default);

    /// <summary>
    /// Packs the project into <paramref name="destination"/>, as it is: its lifecycle scripts are not run, so what
    /// ships is what its build left.
    /// </summary>
    Task<NpmPackage> Pack(NpmProject project, IDirectory destination, CancellationToken ct = default);

    /// <summary>
    /// Publishes the packed package to the registry, with the registry's token; throws when the registry refuses it.
    /// </summary>
    Task Publish(NpmRegistry registry, NpmPackage package, CancellationToken ct = default);
}
