using Ritten.Contracts;
using Ritten.Reporting;

namespace Ritten.Tests.Reporting;

public class PullRequestArtifactStoreTests
{
    [Fact]
    public void KeepsArtifactsInTheOrderTheyWereAdded()
    {
        var store = new PullRequestArtifactStore();

        store.Add(new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "passed"));
        store.Add(new PullRequestArtifact(PullRequestArtifactName.From("Coverage"), "80%"));

        store.Artifacts.Select(a => a.Name.Value).ShouldBe(["Tests", "Coverage"]);
    }

    [Fact]
    public void AddingANameAgainReplacesTheArtifactWhereItStood()
    {
        // A destination keeps one artifact per name, so the run does too: the later account wins.
        var store = new PullRequestArtifactStore();
        store.Add(new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "first"));
        store.Add(new PullRequestArtifact(PullRequestArtifactName.From("Coverage"), "80%"));

        store.Add(new PullRequestArtifact(PullRequestArtifactName.From("tests"), "second"));

        store.Artifacts.Select(a => a.Content).ShouldBe(["second", "80%"]);
    }
}
