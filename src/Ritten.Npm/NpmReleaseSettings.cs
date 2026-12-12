namespace Ritten.Npm;

/// <summary>
/// Where an npm package is published.
/// </summary>
public sealed record NpmReleaseSettings
{
    /// <summary>
    /// The URL of the registry the package is read from and published to.
    /// </summary>
    public string Registry { get; init; } = "https://registry.npmjs.org/";
}
