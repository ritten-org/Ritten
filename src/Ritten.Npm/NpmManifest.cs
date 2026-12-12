namespace Ritten.Npm;

/// <summary>
/// Info taken from a project's <c>package.json</c>.
/// </summary>
/// <param name="Name">The package's name, with its scope when it has one (<c>@scope/name</c>).</param>
/// <param name="Version">The version the project is at.</param>
public sealed record NpmManifest(string Name, string Version);
