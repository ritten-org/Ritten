using System.Net;
using Octokit;
using Octokit.Internal;
using Ritten.Contracts;
using Ritten.GitHub;
using Ritten.Reporting;
using ArtifactResponse = Ritten.GitHub.GitHubPullRequestArtifactClient.ArtifactResponse;
using PublishRequest = Ritten.GitHub.GitHubPullRequestArtifactClient.PublishRequest;

namespace Ritten.Tests.GitHub;

public class GitHubPullRequestArtifactClientTests
{
    private static readonly RepositoryPath Repository = new("example", "repo");

    private readonly IGitHubClient _client = Substitute.For<IGitHubClient>();
    private readonly GitHubPullRequestArtifactClient _artifacts;

    public GitHubPullRequestArtifactClientTests()
    {
        _client.Connection.BaseAddress.Returns(GitHubClient.GitHubApiUrl);
        _artifacts = new GitHubPullRequestArtifactClient(Substitute.For<IWorkflowLog>(), _client);
    }

    [Fact]
    public async Task Publish_PutsTheArtifactByName()
    {
        Respond(HttpStatusCode.Created, new ArtifactResponse { Number = 7, Name = "Ritten - Tests", CommitOid = "0123abcd" });

        var published = await _artifacts.Publish(
            Repository,
            42,
            new PullRequestArtifact(PullRequestArtifactName.From("Ritten - Tests"), "All 5 tests passed."),
            "0123abcd",
            TestContext.Current.CancellationToken);

        await _client.Connection.Received().Put<ArtifactResponse>(
            Arg.Is<Uri>(u => u.OriginalString == "repos/example/repo/pulls/42/artifacts/Ritten%20-%20Tests"),
            Arg.Is<object>(body => body is PublishRequest
                && ((PublishRequest)body).Type == "generic"
                && ((PublishRequest)body).Body == "All 5 tests passed."
                && ((PublishRequest)body).CommitOid == "0123abcd"));
        published.ShouldBe(new GitHubPullRequestArtifact(
            7, PullRequestArtifactName.From("Ritten - Tests"), PullRequestArtifactFormat.Markdown, "0123abcd", "https://github.com/example/repo/pull/42/artifacts/7"));
    }

    [Fact]
    public async Task Publish_SendsHtmlAsGitHubsEmbeddedType()
    {
        Respond(HttpStatusCode.OK, new ArtifactResponse { Number = 3, Name = "Coverage", Type = "embedded_html" });

        var published = await _artifacts.Publish(
            Repository,
            42,
            new PullRequestArtifact(PullRequestArtifactName.From("Coverage"), "<html></html>") { Format = PullRequestArtifactFormat.Html },
            commit: null,
            TestContext.Current.CancellationToken);

        await _client.Connection.Received().Put<ArtifactResponse>(
            Arg.Any<Uri>(),
            Arg.Is<object>(body => ((PublishRequest)body).Type == "embedded_html"));
        published.ShouldNotBeNull().Format.ShouldBe(PullRequestArtifactFormat.Html);
    }

    [Fact]
    public void TheNameIsEscapedWhole_SoTheRequestAddressesTheArtifactItNames()
    {
        var uri = new Uri(GitHubClient.GitHubApiUrl, GitHubPullRequestArtifactClient.ArtifactUri(Repository, 42, PullRequestArtifactName.From("Ritten ünïcode report")));

        uri.AbsoluteUri.ShouldBe("https://api.github.com/repos/example/repo/pulls/42/artifacts/Ritten%20%C3%BCn%C3%AFcode%20report");
    }

    [Fact]
    public void ThePublishBodyIsWrittenInTheApisSpelling()
    {
        // Octokit's own serializer writes the request: snake case, as the API spells it.
        var json = new SimpleJsonSerializer().Serialize(new PublishRequest { Type = "generic", Body = "text", CommitOid = "0123abcd" });

        json.ShouldBe("""{"type":"generic","body":"text","commit_oid":"0123abcd"}""");
    }

    [Fact]
    public void AVersionThatNamesNoCommitLeavesTheFieldOut()
    {
        // The API reads an absent commit as none; an explicit null isn't a spelling it documents.
        var json = new SimpleJsonSerializer().Serialize(new PublishRequest { Type = "generic", Body = "text" });

        json.ShouldBe("""{"type":"generic","body":"text"}""");
    }

    [Fact]
    public void TheApisArtifactIsReadInItsSpelling()
    {
        var artifact = new SimpleJsonSerializer().Deserialize<ArtifactResponse>(
            """{"id":99,"number":7,"type":"embedded_html","name":"Coverage","body":"<p/>","commit_oid":"0123abcd"}""");

        artifact.Number.ShouldBe(7);
        artifact.Name.ShouldBe("Coverage");
        artifact.Type.ShouldBe("embedded_html");
        artifact.CommitOid.ShouldBe("0123abcd");
    }

    [Fact]
    public async Task Delete_DeletesTheArtifactByName()
    {
        await _artifacts.Delete(Repository, 42, PullRequestArtifactName.From("Ritten - Tests"), TestContext.Current.CancellationToken);

        await _client.Connection.Received().Delete(Arg.Is<Uri>(u => u.OriginalString == "repos/example/repo/pulls/42/artifacts/Ritten%20-%20Tests"));
    }

    private void Respond(HttpStatusCode status, ArtifactResponse artifact)
    {
        // Octokit's own response type: a proxy can't be made over the client's internal model.
        var http = Substitute.For<IResponse>();
        http.StatusCode.Returns(status);
        IApiResponse<ArtifactResponse> response = new ApiResponse<ArtifactResponse>(http, artifact);
        _client.Connection.Put<ArtifactResponse>(Arg.Any<Uri>(), Arg.Any<object>()).Returns(response);
    }
}
