using Microsoft.Extensions.Options;
using Ritten.Contracts;
using Ritten.Reporting;

namespace Ritten.Npm.Steps;

/// <summary>
/// Resolves the token for the registry the package is read from and published to.
/// </summary>
/// <param name="job">The job being run.</param>
/// <param name="log">The workflow log.</param>
/// <param name="options">The workflow's npm options.</param>
/// <param name="prompt">The prompt used to ask for a token.</param>
[Step("npm auth", StepKind.Work)]
public class NpmAuthenticate(WorkflowJob job, IWorkflowLog log, IOptions<NpmOptions> options, IWorkflowPrompt prompt)
{
    /// <summary>
    /// Produces the registry, with its token, that <see cref="NpmRead"/> reads and <see cref="NpmPublish"/>
    /// publishes to.
    /// </summary>
    /// <param name="release">Where the package is published.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    public async Task<StepResult<NpmRegistry>> Run(NpmReleaseSettings release, CancellationToken cancellationToken = default)
    {
        var registry = new NpmRegistry(release.Registry);

        if (options.Value.Token is { Length: > 0 } configured)
        {
            log.Detail($"Using the npm token from {NpmOptions.TokenVariable}.");
            return registry.WithToken(configured);
        }

        if (job.DryRun)
        {
            log.Skipped("No token needed: this is a dry run.");
            return registry;
        }

        if (!prompt.IsInteractive)
        {
            return StepResult.Failed($"Publishing to {release.Registry} needs a token. Set {NpmOptions.TokenVariable}.");
        }

        if (await prompt.Secret($"Enter the npm token for {release.Registry}:", cancellationToken) is not { Length: > 0 } token)
        {
            return StepResult.Failed("No token was provided.");
        }

        return registry.WithToken(token);
    }
}
