using System.Globalization;
using System.Net;
using Octokit;
using Ritten.Contracts;
using Ritten.Reporting;

namespace Ritten.GitHub;

/// <summary>
/// Pull request artifacts through GitHub's REST API. Octokit doesn't know the preview's
/// endpoints, so requests go through its connection, which still brings the client's
/// credentials, retries and error mapping.
/// </summary>
internal class GitHubPullRequestArtifactClient(IWorkflowLog log, IGitHubClient client) : IGitHubPullRequestArtifacts
{
    private const string Generic = "generic";
    private const string EmbeddedHtml = "embedded_html";

    public async Task<GitHubPullRequestArtifact?> Publish(
        RepositoryPath repository,
        int pullRequest,
        PullRequestArtifact artifact,
        string? commit,
        CancellationToken ct = default
    )
    {
        // One PUT by name is the whole publish: GitHub answers 201 for a new artifact and 200
        // for a new version of an existing one, so there's nothing to look up first.
        var response = await client.Connection.Put<ArtifactResponse>(
            ArtifactUri(repository, pullRequest, artifact.Name),
            new PublishRequest
            {
                Type = TypeOf(artifact.Format),
                Body = artifact.Content,
                CommitOid = commit
            });

        var published = ToPublished(repository, pullRequest, response.Body);
        log.Detail(response.HttpResponse.StatusCode == HttpStatusCode.Created
            ? $"Published {artifact.Name} to PR #{pullRequest}."
            : $"Published a new version of {artifact.Name} to PR #{pullRequest}.");
        return published;
    }

    public async Task<IReadOnlyList<GitHubPullRequestArtifact>> List(
        RepositoryPath repository,
        int pullRequest,
        CancellationToken ct = default)
    {
        var artifacts = await new ApiConnection(client.Connection).GetAll<ArtifactResponse>(ArtifactsUri(repository, pullRequest));
        return [.. artifacts.Select(a => ToPublished(repository, pullRequest, a))];
    }

    public async Task Delete(RepositoryPath repository, int pullRequest, PullRequestArtifactName name, CancellationToken ct = default)
    {
        await client.Connection.Delete(ArtifactUri(repository, pullRequest, name));
        log.Detail($"Deleted {name} from PR #{pullRequest}.");
    }

    /// <summary>
    /// The address of a pull request's artifacts.
    /// </summary>
    internal static Uri ArtifactsUri(RepositoryPath repository, int pullRequest) => new(ArtifactsPath(repository, pullRequest), UriKind.Relative);

    /// <summary>
    /// The address of one artifact, by name. A name may hold spaces and any letter, so it's escaped
    /// whole — and a name of only digits would be read as an artifact's number, which is why GitHub
    /// discourages them.
    /// </summary>
    internal static Uri ArtifactUri(RepositoryPath repository, int pullRequest, PullRequestArtifactName name) =>
        new($"{ArtifactsPath(repository, pullRequest)}/{Uri.EscapeDataString(name.Value)}", UriKind.Relative);

    // Built as text: a Uri reads back unescaped, which would undo the escaping of a name joined to it.
    private static string ArtifactsPath(RepositoryPath repository, int pullRequest) => string.Create(
        CultureInfo.InvariantCulture,
        $"repos/{Uri.EscapeDataString(repository.Owner)}/{Uri.EscapeDataString(repository.Name)}/pulls/{pullRequest}/artifacts");

    private static string TypeOf(PullRequestArtifactFormat format) =>
        format == PullRequestArtifactFormat.Html ? EmbeddedHtml : Generic;

    private GitHubPullRequestArtifact ToPublished(RepositoryPath repository, int pullRequest, ArtifactResponse artifact) => new(
        artifact.Number,
        // GitHub holds names to the same rules, so one it returns is already normalised.
        PullRequestArtifactName.From(artifact.Name ?? ""),
        // An artifact saved without a type is generic: the API leaves the field out.
        artifact.Type == EmbeddedHtml ? PullRequestArtifactFormat.Html : PullRequestArtifactFormat.Markdown,
        string.IsNullOrEmpty(artifact.CommitOid) ? null : artifact.CommitOid,
        string.Create(CultureInfo.InvariantCulture, $"{WebRoot()}/{repository}/pull/{pullRequest}/artifacts/{artifact.Number}"));

    /// <summary>
    /// The web root the API's host serves: the API doesn't return an artifact's page, so it's
    /// built the way GitHub addresses one.
    /// </summary>
    private string WebRoot()
    {
        var api = client.Connection.BaseAddress;
        return api.Host.Equals("api.github.com", StringComparison.OrdinalIgnoreCase)
            ? "https://github.com"
            : api.GetLeftPart(UriPartial.Authority);
    }

    /// <summary>
    /// The body of a publish, in the API's spelling: Octokit's serializer writes properties in
    /// snake case and leaves a null out, which is how a version names no commit.
    /// </summary>
    internal sealed class PublishRequest
    {
        public required string Type { get; init; }

        public required string Body { get; init; }

        public string? CommitOid { get; init; }
    }

    /// <summary>
    /// An artifact as the API returns it; any of its fields may be absent.
    /// </summary>
    internal sealed class ArtifactResponse
    {
        public int Number { get; set; }

        public string? Name { get; set; }

        public string? Type { get; set; }

        public string? CommitOid { get; set; }
    }
}
