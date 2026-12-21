using System.Net;
using Microsoft.Extensions.Options;
using Octokit;
using Ritten.Contracts;
using Ritten.GitHub;
using Ritten.Reporting;
using WorkflowJob = Ritten.Contracts.WorkflowJob;

namespace Ritten.Tests.GitHub;

public class GitHubPullRequestArtifactSinkTests
{
    private static readonly RepositoryPath Repository = new("example", "repo");
    private static readonly WorkflowJob Job = new("Ritten", "check");

    private readonly IGitHubPullRequestArtifacts _client = Substitute.For<IGitHubPullRequestArtifacts>();
    private readonly IWorkflowLog _log = Substitute.For<IWorkflowLog>();
    private readonly GitHubActionsOptions _options = new() { PullRequestNumber = 42, Repository = Repository, HeadCommit = "0123abcd" };

    [Fact]
    public async Task PublishesEachArtifactForTheCommitTheRunBuilt()
    {
        await Sink().Publish(
            [
                new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "## Tests"),
                new PullRequestArtifact(PullRequestArtifactName.From("Coverage"), "<html></html>") { Format = PullRequestArtifactFormat.Html }
            ],
            TestContext.Current.CancellationToken);

        await _client.Received().Publish(
            Repository, 42, new PullRequestArtifact(PullRequestArtifactName.From("Ritten - Tests"), "## Tests"), "0123abcd", TestContext.Current.CancellationToken);
        await _client.Received().Publish(
            Repository,
            42,
            new PullRequestArtifact(PullRequestArtifactName.From("Ritten - Coverage"), "<html></html>") { Format = PullRequestArtifactFormat.Html },
            "0123abcd",
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task NamesEachSubjectsArtifactsApart()
    {
        // Two subjects of one workflow publish side by side; the same names would overwrite each other.
        await Sink(new WorkflowJob("Ritten", "check", Subject: "caddy/infrastructure"))
            .Publish([new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "x")], TestContext.Current.CancellationToken);

        await _client.Received().Publish(
            Repository,
            42,
            Arg.Is<PullRequestArtifact>(a => a.Name.Value == "Ritten caddy infrastructure - Tests"),
            "0123abcd",
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task DoesNothingOutsideOfAPullRequest()
    {
        _options.PullRequestNumber = null;

        await Sink().Publish([new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "x")], TestContext.Current.CancellationToken);

        await _client.DidNotReceiveWithAnyArgs().Publish(default!, default, default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task PublishesNothingWhenItCantTellWhichCommitTheRunBuilt()
    {
        // A version naming no commit would be listed as current whatever was pushed after it.
        _options.HeadCommit = null;

        await Sink().Publish([new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "x")], TestContext.Current.CancellationToken);

        await _client.DidNotReceiveWithAnyArgs().Publish(default!, default, default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StopsQuietlyWhereArtifactsArentAvailable()
    {
        // Most repositories don't have the preview: saying so is a detail, not a warning on every run.
        _client.Publish(default!, default, default!, default, TestContext.Current.CancellationToken)
            .ReturnsForAnyArgs<GitHubPullRequestArtifact?>(_ => throw new NotFoundException("Not Found", HttpStatusCode.NotFound));

        await Sink().Publish([new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "x"), new PullRequestArtifact(PullRequestArtifactName.From("Coverage"), "y")], TestContext.Current.CancellationToken);

        await _client.ReceivedWithAnyArgs(1).Publish(default!, default, default!, default, TestContext.Current.CancellationToken);
        _log.Received().Detail(Arg.Is<string>(m => m.Contains("preview")));
    }

    private GitHubPullRequestArtifactSink Sink(WorkflowJob? job = null) =>
        new(new RunContext { Title = "Ritten" }, job ?? Job, Options.Create(_options), _client, _log);
}
