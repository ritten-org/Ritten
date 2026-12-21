namespace Ritten.Contracts;

/// <summary>
/// The format a <see cref="PullRequestArtifact"/> is written in.
/// </summary>
public enum PullRequestArtifactFormat
{
    /// <summary>
    /// GitHub-flavored Markdown.
    /// </summary>
    Markdown,

    /// <summary>
    /// A complete HTML page.
    /// </summary>
    Html
}
