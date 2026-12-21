namespace Ritten.Contracts;

/// <summary>
/// Describes a document produced by a workflow run and attached to a pull request.
/// </summary>
/// <param name="Name">What the artifact is called, e.g. <c>Code Coverage</c>.</param>
/// <param name="Content">The document's text.</param>
///
public sealed record PullRequestArtifact(PullRequestArtifactName Name, string Content)
{
    /// <summary>
    /// The language <see cref="Content"/> is written in.
    /// </summary>
    public PullRequestArtifactFormat Format { get; init; } = PullRequestArtifactFormat.Markdown;
}
