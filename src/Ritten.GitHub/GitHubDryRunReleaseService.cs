using Ritten.Contracts.FileSystem;
using Ritten.Reporting;

namespace Ritten.GitHub;

/// <summary>
/// Reports what would be released instead of releasing it.
/// </summary>
internal class GitHubDryRunReleaseService(IWorkflowLog log) : IGitHubReleaseService
{
    /// <inheritdoc />
    public Task<bool> Exists(RepositoryPath repository, string tag, CancellationToken cancellationToken = default)
    {
        // Nothing is being created, so nothing it created is in the way.
        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task Create(RepositoryPath repository, string tag, string title, string notes, bool makeLatest = true, CancellationToken cancellationToken = default)
    {
        log.Skipped($"Would create the GitHub release {title} for tag {tag} in {repository}, {(makeLatest ? "marked latest" : "not marked latest")}.");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task Attach(RepositoryPath repository, string tag, IReadOnlyList<IFile> files, CancellationToken cancellationToken = default)
    {
        foreach (var file in files)
        {
            log.Skipped($"Would attach {file.Name} to the GitHub release for tag {tag} in {repository}.");
        }

        return Task.CompletedTask;
    }
}
