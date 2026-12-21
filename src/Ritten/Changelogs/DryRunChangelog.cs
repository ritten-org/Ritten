using Ritten.Contracts.FileSystem;
using Ritten.Reporting;

namespace Ritten.Changelogs;

/// <summary>
/// Reports what would be written instead of writing it. Reading, parsing, and rendering pass
/// through, so a rehearsal still narrates exactly what the file would say.
/// </summary>
internal class DryRunChangelog(IWorkflowLog log, IChangelog inner) : IChangelog
{
    /// <inheritdoc />
    public Task<Changelog> Read(IFile file, CancellationToken ct = default) =>
        inner.Read(file, ct);

    /// <inheritdoc />
    public Task<ChangelogEntry> ReadEntry(IFile file, CancellationToken ct = default) =>
        inner.ReadEntry(file, ct);

    /// <inheritdoc />
    public Task Write(IFile file, Changelog changelog, CancellationToken ct = default)
    {
        log.Skipped($"Would write {file.Name}.");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task WriteEntry(IFile file, ChangelogEntry entry, CancellationToken ct = default)
    {
        log.Skipped($"Would write {file.Name}.");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Changelog Parse(string changelog) => inner.Parse(changelog);

    /// <inheritdoc />
    public ChangelogEntry ParseEntry(string changelog) => inner.ParseEntry(changelog);

    /// <inheritdoc />
    public string Render(Changelog changelog) => inner.Render(changelog);

    /// <inheritdoc />
    public string RenderEntry(ChangelogEntry entry) => inner.RenderEntry(entry);

    /// <inheritdoc />
    public IReadOnlyCollection<ChangelogLink> GenerateLinks(Changelog changelog, ChangelogRepository repository) =>
        inner.GenerateLinks(changelog, repository);
}
