using Microsoft.Extensions.Options;
using Ritten.Contracts;
using Ritten.Reporting;
using Ritten.Reporting.Sinks;
using ApiException = Octokit.ApiException;
using ForbiddenException = Octokit.ForbiddenException;
using NotFoundException = Octokit.NotFoundException;

namespace Ritten.GitHub;

/// <summary>
/// Publishes the run's artifacts to the pull request's Artifacts tab.
/// </summary>
internal class GitHubPullRequestArtifactSink(
    RunContext context,
    WorkflowJob current,
    IOptions<GitHubActionsOptions> options,
    IGitHubPullRequestArtifacts client,
    IWorkflowLog log
) : IPullRequestArtifactSink
{
    public async Task Publish(IReadOnlyList<PullRequestArtifact> artifacts, CancellationToken ct = default)
    {
        var actions = options.Value;
        if (!actions.IsPullRequest || actions.Repository is not { } repository)
        {
            return;
        }

        if (actions.HeadCommit is not { } commit)
        {
            log.Detail("The pull request's head commit isn't in the run's event, so no artifacts were published.");
            return;
        }

        // The run's title goes in every name, so two workflows' — or two subjects' — artifacts of one name stay apart.
        var title = context.TitleOf(current);
        foreach (var artifact in artifacts)
        {
            try
            {
                await client.Publish(repository, actions.PullRequestNumber.Value, artifact with { Name = artifact.Name.WithPrefix(title) }, commit, ct);
            }
            catch (ApiException ex) when (ex is NotFoundException or ForbiddenException)
            {
                // The likeliest reasons are ones a run can't fix: the preview isn't enabled, or the
                // token can't write to the pull request (as a fork's can't). A warning on every run
                // of every repository without the preview would teach people to ignore warnings.
                log.Detail($"Pull request artifacts aren't available to this run ({ex.Message}); they're a GitHub preview, "
                    + "and need a token with pull-requests: write.");
                return;
            }
        }
    }
}
