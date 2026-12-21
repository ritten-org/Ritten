using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Ritten.GitHub;

/// <summary>
/// What the GitHub Actions runtime knows about the run that triggered it.
/// </summary>
public class GitHubActionsOptions
{
    /// <summary>
    /// The ID of the repository the workflow is running against.
    /// </summary>
    public long? RepositoryId { get; set; }

    /// <summary>
    /// The owner and name of the repository the workflow is running against.
    /// </summary>
    public RepositoryPath? Repository { get; set; }

    /// <summary>
    /// The number of the pull request that triggered the run, if there is one.
    /// </summary>
    public int? PullRequestNumber { get; set; }

    /// <summary>
    /// The ref the pull request wants to merge into, if the run is one.
    /// </summary>
    public string? BaseRef { get; set; }

    /// <summary>
    /// The commit at the head of the pull request as the run was triggered, if the run is one.
    /// </summary>
    /// <remarks>
    /// Not <c>GITHUB_SHA</c>: a pull request run builds a merge commit GitHub made for it, which
    /// belongs to no branch and which nobody reviewing the pull request ever sees. Nor the pull
    /// request's head as the API gives it now, which a later push may already have moved past what
    /// this run built.
    /// </remarks>
    public string? HeadCommit { get; set; }

    /// <summary>
    /// The web page for the current workflow run, where the logs live.
    /// </summary>
    public string? RunUrl { get; set; }

    /// <summary>
    /// The path to the GitHub Actions job summary file, if available.
    /// </summary>
    public string? SummaryFile { get; set; }

    /// <summary>
    /// True if the run was triggered by a pull request, otherwise false.
    /// </summary>
    [MemberNotNullWhen(true, nameof(PullRequestNumber))]
    public bool IsPullRequest => PullRequestNumber != null;

    /// <summary>
    /// Configures the given options from the given environment.
    /// </summary>
    /// <param name="options">The options to configure.</param>
    /// <param name="envVar">Reads an environment variable.</param>
    /// <param name="readFile">Reads a file the runner wrote; the real file system when null.</param>
    internal static void ConfigureFromEnvironment(GitHubActionsOptions options, Func<string, string?> envVar, Func<string, string?>? readFile = null)
    {
        options.RepositoryId = ParseRepositoryId(envVar(GitHubEnvironment.RepositoryId));
        options.Repository = ParseRepository(envVar(GitHubEnvironment.Repository));
        options.HeadCommit = ReadHeadCommit(envVar(GitHubEnvironment.EventPath), readFile ?? GitHubEnvironment.ReadFile);
        options.PullRequestNumber = ParsePullRequestNumber(envVar(GitHubEnvironment.Ref));
        options.BaseRef = envVar(GitHubEnvironment.BaseRef);
        options.SummaryFile = envVar(GitHubEnvironment.StepSummary);
        options.RunUrl = BuildRunUrl(envVar(GitHubEnvironment.ServerUrl), envVar(GitHubEnvironment.Repository), envVar(GitHubEnvironment.RunId));
    }

    private static string? BuildRunUrl(string? serverUrl, string? repository, string? runId) =>
        string.IsNullOrEmpty(serverUrl) || string.IsNullOrEmpty(repository) || string.IsNullOrEmpty(runId)
            ? null
            : $"{serverUrl}/{repository}/actions/runs/{runId}";

    private static RepositoryPath? ParseRepository(string? value) =>
        value?.Split('/') is [{ Length: > 0 } owner, { Length: > 0 } name] ? new RepositoryPath(owner, name) : null;

    /// <summary>
    /// The pull request's head commit, from the event that triggered the run; <c>pull_request</c>
    /// and <c>pull_request_target</c> both carry it at <c>pull_request.head.sha</c>.
    /// </summary>
    private static string? ReadHeadCommit(string? eventPath, Func<string, string?> readFile)
    {
        if (eventPath is null || readFile(eventPath) is not { } json)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("pull_request", out var pullRequest)
                && pullRequest.ValueKind == JsonValueKind.Object
                && pullRequest.TryGetProperty("head", out var head)
                && head.ValueKind == JsonValueKind.Object
                && head.TryGetProperty("sha", out var sha)
                && sha.ValueKind == JsonValueKind.String
                && sha.GetString() is { Length: > 0 } commit
                    ? commit
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static long? ParseRepositoryId(string? value) =>
        long.TryParse(value, out var repositoryId) ? repositoryId : null;

    private static int? ParsePullRequestNumber(string? githubRef)
    {
        // Pull request runs check out a ref of the form `refs/pull/<number>/merge`.
        if (githubRef?.StartsWith("refs/pull/") != true)
        {
            return null;
        }

        return int.TryParse(githubRef.Split('/')[2], out var pullRequestNumber) ? pullRequestNumber : null;
    }
}
