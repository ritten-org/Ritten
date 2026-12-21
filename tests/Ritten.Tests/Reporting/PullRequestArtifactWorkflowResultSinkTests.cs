using Microsoft.Extensions.Options;
using Ritten.Contracts;
using Ritten.Engine.Runs;
using Ritten.Reporting;
using Ritten.Reporting.Sinks;
using Ritten.Tests.Support;

namespace Ritten.Tests.Reporting;

public class PullRequestArtifactWorkflowResultSinkTests
{
    private readonly PullRequestArtifactStore _artifacts = new();
    private readonly PullRequestArtifactOptions _options = new();

    [Fact]
    public async Task LeavesTheReportOutUnlessAskedFor()
    {
        // The report's other sinks already keep it; an artifact of it is a choice.
        await Sink().Publish(Report(), TestContext.Current.CancellationToken);

        _artifacts.Artifacts.ShouldBeEmpty();
    }

    [Fact]
    public async Task KeepsTheReportEveryOtherSinkPublishes_RenderedAsTheyRenderIt()
    {
        _options.PublishReport = true;
        var report = Report();

        await Sink().Publish(report, TestContext.Current.CancellationToken);

        _artifacts.Artifacts.ShouldHaveSingleItem().ShouldBe(
            new PullRequestArtifact(_options.ReportName, new MarkdownReportRenderer().Render(report)));
    }

    [Fact]
    public async Task KeepsTheReportUnderTheConfiguredName()
    {
        _options.PublishReport = true;
        _options.ReportName = PullRequestArtifactName.From("Build report");

        await Sink().Publish(Report(), TestContext.Current.CancellationToken);

        _artifacts.Artifacts.ShouldHaveSingleItem().Name.ShouldBe(PullRequestArtifactName.From("Build report"));
    }

    [Fact]
    public async Task KeepsNoReportForARunWithNothingToSay()
    {
        _options.PublishReport = true;
        var silent = new WorkflowReport("Test", Succeeded: true, [], StoppedAt: new StepOutcome(Step.FromType<FirstStep>(), StepResult.NothingToDo));

        await Sink().Publish(silent, TestContext.Current.CancellationToken);

        _artifacts.Artifacts.ShouldBeEmpty();
    }

    private static WorkflowReport Report() =>
        new("Test", Succeeded: true, [new ReportSection(SectionName.Build).Success("Built.")]);

    private PullRequestArtifactWorkflowResultSink Sink() => new(Options.Create(_options), new MarkdownReportRenderer(), _artifacts);
}
