using Ritten.Contracts;
using Ritten.Reporting;

namespace Ritten.GitHub;

/// <summary>
/// Reports what would be published to or deleted from a pull request instead of doing it, and
/// reads through the real client.
/// </summary>
internal class GitHubDryRunPullRequestArtifacts(IGitHubPullRequestArtifacts inner, IWorkflowLog log) : IGitHubPullRequestArtifacts
{
    /// <inheritdoc />
    public Task<GitHubPullRequestArtifact?> Publish(
        RepositoryPath repository,
        int pullRequest,
        PullRequestArtifact artifact,
        string? commit,
        CancellationToken ct = default)
    {
        log.Skipped($"Would publish {artifact.Name} to PR #{pullRequest}"
            + (commit is not null ? $" for {commit[..Math.Min(7, commit.Length)]}." : "."));
        return Task.FromResult<GitHubPullRequestArtifact?>(null);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<GitHubPullRequestArtifact>> List(RepositoryPath repository, int pullRequest, CancellationToken ct = default) =>
        inner.List(repository, pullRequest, ct);

    /// <inheritdoc />
    public Task Delete(RepositoryPath repository, int pullRequest, PullRequestArtifactName name, CancellationToken ct = default)
    {
        log.Skipped($"Would delete {name} from PR #{pullRequest}.");
        return Task.CompletedTask;
    }
}
