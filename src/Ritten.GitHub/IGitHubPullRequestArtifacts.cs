using Ritten.Contracts;

namespace Ritten.GitHub;

/// <summary>
/// Publishes documents to GitHub pull requests' Artifacts tab.
/// </summary>
public interface IGitHubPullRequestArtifacts
{
    /// <summary>
    /// Publishes the artifact: creating it, or updating it, keeping the earlier versions in its history.
    /// </summary>
    /// <param name="repository">The repository the pull request belongs to.</param>
    /// <param name="pullRequest">The pull request's number.</param>
    /// <param name="artifact">The artifact to publish.</param>
    /// <param name="commit">The full ID of the commit this version describes, or null for none.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns>The artifact as the pull request now holds it, or null when nothing was published, as in a dry run.</returns>
    Task<GitHubPullRequestArtifact?> Publish(
        RepositoryPath repository,
        int pullRequest,
        PullRequestArtifact artifact,
        string? commit,
        CancellationToken ct = default
    );

    /// <summary>
    /// Lists the artifacts attached to a pull request.
    /// </summary>
    /// <param name="repository">The repository the pull request belongs to.</param>
    /// <param name="pullRequest">The pull request's number.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<GitHubPullRequestArtifact>> List(RepositoryPath repository, int pullRequest, CancellationToken ct = default);

    /// <summary>
    /// Deletes the publisher's artifact with the given name, history and all.
    /// </summary>
    /// <param name="repository">The repository the pull request belongs to.</param>
    /// <param name="pullRequest">The pull request's number.</param>
    /// <param name="name">The artifact's name.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    Task Delete(RepositoryPath repository, int pullRequest, PullRequestArtifactName name, CancellationToken ct = default);
}
