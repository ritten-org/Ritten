using Ritten.Contracts;
using Ritten.Engine.Runs;
using Ritten.Engine.Workflows;
using Ritten.Reporting.Sinks;

namespace Ritten.Reporting;

/// <summary>
/// Publishes the final build report to every registered sink when the workflow finishes.
/// </summary>
internal class WorkflowReportPublisher(
    IJob running,
    WorkflowJob current,
    IWorkflowLog log,
    RunContext context,
    IWorkflowReport report,
    IPullRequestArtifacts artifacts,
    IEnumerable<IWorkflowResultSink> resultSinks,
    IEnumerable<IPullRequestArtifactSink> artifactSinks
) : IWorkflowProgress
{
    /// <inheritdoc />
    public async Task OnWorkflowStarted(WorkflowJob job, CancellationToken ct)
    {
        if (!running.Reports)
        {
            return;
        }

        foreach (var sink in resultSinks)
        {
            try
            {
                await sink.Started(job, ct);
            }
            catch (Exception ex)
            {
                log.Warning($"Failed to announce the run via {sink.GetType().Name}", ex);
            }
        }
    }

    /// <inheritdoc />
    public Task OnStepStarted(Step step, CancellationToken ct) => Task.CompletedTask;

    /// <inheritdoc />
    public Task OnStepCompleted(Step step, StepResult result, CancellationToken ct) => Task.CompletedTask;

    /// <inheritdoc />
    public async Task OnWorkflowCompleted(WorkflowResult result, CancellationToken ct)
    {
        if (running.Reports)
        {
            await PublishReport(result, ct);
        }

        await PublishArtifacts(ct);
    }

    private async Task PublishReport(WorkflowResult result, CancellationToken ct)
    {
        var finished = new WorkflowReport(context.TitleOf(current), result.IsSuccess, report.Sections, result.FailedStep, result.StoppedAt);
        foreach (var sink in resultSinks)
        {
            try
            {
                await sink.Publish(finished, ct);
            }
            catch (Exception ex)
            {
                log.Warning($"Failed to publish the build report via {sink.GetType().Name}", ex);
            }
        }
    }

    private async Task PublishArtifacts(CancellationToken ct)
    {
        if (artifacts.Artifacts.Count == 0)
        {
            return;
        }

        foreach (var sink in artifactSinks)
        {
            try
            {
                await sink.Publish(artifacts.Artifacts, ct);
            }
            catch (Exception ex)
            {
                log.Warning($"Failed to publish the run's artifacts via {sink.GetType().Name}", ex);
            }
        }
    }
}
