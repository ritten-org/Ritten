using Ritten.Contracts;
using Ritten.Engine.Runs;

namespace Ritten.Reporting;

/// <summary>
/// Receives lifecycle notifications from the workflow runner.
/// </summary>
public interface IWorkflowProgress
{
    /// <summary>
    /// Called when the job is about to start.
    /// </summary>
    Task OnWorkflowStarted(WorkflowJob job, CancellationToken ct = default);

    /// <summary>
    /// Called when a step is about to run.
    /// </summary>
    Task OnStepStarted(Step step, CancellationToken ct = default);

    /// <summary>
    /// Called when a step has finished executing.
    /// </summary>
    Task OnStepCompleted(Step step, StepResult result, CancellationToken ct = default);

    /// <summary>
    /// Called when the workflow has finished executing.
    /// </summary>
    Task OnWorkflowCompleted(WorkflowResult result, CancellationToken ct = default);
}
