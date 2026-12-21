using Ritten.Contracts;

namespace Ritten.GitHub;

/// <summary>
/// An artifact as a pull request holds it.
/// </summary>
/// <param name="Number">The artifact's number, unique within its pull request.</param>
/// <param name="Name">What the artifact is called.</param>
/// <param name="Format">The language its current version is written in.</param>
/// <param name="Commit">The commit its current version describes, or null for none.</param>
/// <param name="Url">The artifact's page on GitHub.</param>
public sealed record GitHubPullRequestArtifact(int Number, PullRequestArtifactName Name, PullRequestArtifactFormat Format, string? Commit, string Url);
