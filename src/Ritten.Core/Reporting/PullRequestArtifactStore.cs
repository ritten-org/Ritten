using Ritten.Contracts;

namespace Ritten.Reporting;

/// <summary>
/// Holds the run's artifacts in memory until the run finishes and its sinks take them.
/// </summary>
internal class PullRequestArtifactStore : IPullRequestArtifacts
{
    private readonly Dictionary<PullRequestArtifactName, PullRequestArtifact> _artifacts = [];

    public IReadOnlyList<PullRequestArtifact> Artifacts => [.. _artifacts.Values];

    public void Add(PullRequestArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(artifact);
        _artifacts[artifact.Name] = artifact;
    }
}
