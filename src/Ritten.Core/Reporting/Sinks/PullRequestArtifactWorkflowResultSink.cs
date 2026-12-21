using Microsoft.Extensions.Options;
using Ritten.Contracts;

namespace Ritten.Reporting.Sinks;

/// <summary>
/// Propagates the workflow report to the PR artifacts.
/// </summary>
/// <param name="renderer">The renderer that turns the report into markdown.</param>
/// <param name="artifacts">The run's artifacts.</param>
/// <param name="options">Whether the report is published as an artifact.</param>
internal class PullRequestArtifactWorkflowResultSink(
    IOptions<PullRequestArtifactOptions> options,
    MarkdownReportRenderer renderer,
    IPullRequestArtifacts artifacts
) : IWorkflowResultSink
{
    /// <inheritdoc />
    public Task Publish(WorkflowReport report, CancellationToken ct = default)
    {
        // A run with nothing to say leaves no report behind, here as in the comment.
        if (options.Value.PublishReport && !report.IsSilent)
        {
            artifacts.Add(new PullRequestArtifact(options.Value.ReportName, renderer.Render(report)));
        }

        return Task.CompletedTask;
    }
}
