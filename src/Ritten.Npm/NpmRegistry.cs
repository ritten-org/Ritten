namespace Ritten.Npm;

/// <summary>
/// An npm registry, with the token sent to it.
/// </summary>
/// <param name="Url">The registry's URL (e.g. <c>https://registry.npmjs.org/</c>).</param>
public sealed record NpmRegistry(string Url)
{
    /// <summary>
    /// The token sent to the registry: publishing needs one, and so does reading a private registry. Without one,
    /// npm reads as anyone.
    /// </summary>
    public string? Token { get; init; }

    /// <summary>
    /// The registry as npm keys its settings: its URL without the scheme, ending in a slash
    /// (<c>//registry.npmjs.org/</c>).
    /// </summary>
    internal string NerfDart
    {
        get
        {
            var url = new Uri(Url.EndsWith('/') ? Url : $"{Url}/");
            return $"//{url.Authority}{url.AbsolutePath}";
        }
    }

    /// <summary>
    /// Returns a copy of the registry with the given token.
    /// </summary>
    public NpmRegistry WithToken(string token) => this with { Token = token };

    /// <summary>
    /// The registry's URL alone: a record would print its token too, and a registry is written into logs.
    /// </summary>
    public override string ToString() => Url;
}
