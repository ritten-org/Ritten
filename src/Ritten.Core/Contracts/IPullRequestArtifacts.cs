namespace Ritten.Contracts;

/// <summary>
/// The artifacts the current run has produced so far.
/// </summary>
public interface IPullRequestArtifacts
{
    /// <summary>
    /// The artifacts added so far, in the order they were first added.
    /// </summary>
    IReadOnlyList<PullRequestArtifact> Artifacts { get; }

    /// <summary>
    /// Adds an artifact, replacing one the run already holds by the same name.
    /// </summary>
    /// <param name="artifact">The artifact to add.</param>
    void Add(PullRequestArtifact artifact);
}
