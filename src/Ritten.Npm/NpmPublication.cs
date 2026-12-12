namespace Ritten.Npm;

/// <summary>
/// Whether the project's version is on the registry yet.
/// </summary>
/// <param name="Name">The package's name, with its scope when it has one.</param>
/// <param name="Version">The project's version, from its <c>package.json</c>.</param>
/// <param name="Published">Whether the registry already holds that version.</param>
public sealed record NpmPublication(string Name, string Version, bool Published);
