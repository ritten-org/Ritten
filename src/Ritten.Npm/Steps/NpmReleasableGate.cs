using Ritten.Contracts;
using Ritten.Reporting;

namespace Ritten.Npm.Steps;

/// <summary>
/// Ends a deploy successfully when the project's version is on the registry already.
/// </summary>
/// <param name="log">The workflow log.</param>
[Step("npm releasable gate", StepKind.Gate)]
public class NpmReleasableGate(IWorkflowLog log)
{
    /// <summary>
    /// Stops the job, successfully, when there is nothing to publish.
    /// </summary>
    /// <param name="publication">Whether the version is on the registry (see <see cref="NpmRead"/>).</param>
    public StepResult Run(NpmPublication publication)
    {
        if (publication.Published)
        {
            log.Skipped($"{publication.Name} {publication.Version} is already published; nothing to deploy.");
            return StepResult.NothingToDo;
        }

        return StepResult.Successful;
    }
}
