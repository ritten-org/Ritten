using Ritten.Contracts;

namespace Ritten.Reporting.Sinks;

/// <summary>
/// A destination the finished run's artifacts are published to.
/// </summary>
public interface IPullRequestArtifactSink
{
    /// <summary>
    /// Publishes the run's artifacts. Called when the run finishes, when there are artifacts to process..
    /// </summary>
    /// <param name="artifacts">The artifacts, in the order the run added them.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    Task Publish(IReadOnlyList<PullRequestArtifact> artifacts, CancellationToken ct = default);
}
