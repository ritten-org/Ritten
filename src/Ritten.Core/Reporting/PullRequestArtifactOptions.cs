using Ritten.Contracts;

namespace Ritten.Reporting;

/// <summary>
/// How a run's artifacts are published.
/// </summary>
public class PullRequestArtifactOptions
{
    /// <summary>
    /// The name the report is published under when <see cref="PublishReport"/> is set.
    /// </summary>
    public PullRequestArtifactName ReportName { get; set; } = PullRequestArtifactName.From("Report");

    /// <summary>
    /// Whether the finished report is published as an artifact too.
    /// </summary>
    public bool PublishReport { get; set; }
}
