using Ritten.Contracts;
using Ritten.Engine.Workflows;
using Wolfe.Toolbox.Results;

namespace Ritten.Engine.Rules;

/// <summary>
/// Requires a gate before the first publish step: nothing irreversible happens until something
/// has had the chance to stop the job.
/// </summary>
public sealed class GateBeforePublish : IJobRule
{
    /// <inheritdoc />
    public IEnumerable<Error> Check(IJob job)
    {
        var firstPublish = job.Steps.FirstOrDefault(s => s.Kind == StepKind.Publish);
        if (firstPublish is null)
        {
            yield break;
        }

        if (job.Steps.TakeWhile(s => s != firstPublish).All(s => s.Kind != StepKind.Gate))
        {
            yield return Error.Invalid($"'{firstPublish.Name}' is irreversible, but no gate runs before it. Add a gate ahead of the first publish step.");
        }
    }
}
