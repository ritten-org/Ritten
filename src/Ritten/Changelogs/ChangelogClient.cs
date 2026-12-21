using Ritten.Contracts.FileSystem;

namespace Ritten.Changelogs;

internal class ChangelogClient : IChangelog
{
    /// <inheritdoc />
    public async Task<Changelog> Read(IFile file, CancellationToken ct = default)
    {
        using var reader = new StreamReader(file.OpenRead());
        return Parse(await reader.ReadToEndAsync(ct));
    }

    /// <inheritdoc />
    public async Task<ChangelogEntry> ReadEntry(IFile file, CancellationToken ct = default)
    {
        using var reader = new StreamReader(file.OpenRead());
        return ParseEntry(await reader.ReadToEndAsync(ct));
    }

    /// <inheritdoc />
    public Task Write(IFile file, Changelog changelog, CancellationToken ct = default) =>
        WriteText(file, Render(changelog), ct);

    /// <inheritdoc />
    public Task WriteEntry(IFile file, ChangelogEntry entry, CancellationToken ct = default) =>
        WriteText(file, RenderEntry(entry), ct);

    /// <inheritdoc />
    public Changelog Parse(string changelog) => ChangelogParser.Parse(changelog);

    /// <inheritdoc />
    public ChangelogEntry ParseEntry(string changelog) => ChangelogParser.ParseEntry(changelog);

    /// <inheritdoc />
    public string Render(Changelog changelog) => ChangelogRenderer.Render(changelog);

    /// <inheritdoc />
    public string RenderEntry(ChangelogEntry entry) => ChangelogRenderer.RenderEntry(entry);

    /// <inheritdoc />
    public IReadOnlyCollection<ChangelogLink> GenerateLinks(Changelog changelog, ChangelogRepository repository) =>
        ChangelogLinkGenerator.Generate(changelog, repository);

    private static Task WriteText(IFile file, string text, CancellationToken ct) =>
        file.WriteAllText(text, ct: ct);
}
