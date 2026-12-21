using Ritten.Contracts;
using Ritten.Engine.Runs;
using Ritten.Reporting;
using Ritten.Reporting.Sinks;
using Ritten.Tests.Support;

namespace Ritten.Tests.Reporting;

public class WorkflowReportPublisherTests
{
    private static readonly WorkflowJob Job = new("Test", "check", DryRun: false);

    private readonly IWorkflowResultSink _first = Substitute.For<IWorkflowResultSink>();
    private readonly IWorkflowResultSink _second = Substitute.For<IWorkflowResultSink>();
    private readonly IPullRequestArtifactSink _artifactSink = Substitute.For<IPullRequestArtifactSink>();
    private readonly IPullRequestArtifactSink _otherArtifactSink = Substitute.For<IPullRequestArtifactSink>();
    private readonly PullRequestArtifactStore _artifacts = new();

    [Fact]
    public async Task OnWorkflowStarted_AnnouncesTheRunToEverySink()
    {
        await Publisher().OnWorkflowStarted(Job, TestContext.Current.CancellationToken);

        await _first.Received().Started(Job, TestContext.Current.CancellationToken);
        await _second.Received().Started(Job, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task OnWorkflowCompleted_ComposesTheReportOnceForEverySink()
    {
        var report = new WorkflowReportBuilder();
        report.Section(SectionName.Build).Failure("The solution failed to build.");

        await Publisher(report).OnWorkflowCompleted(new WorkflowResult(ExitCode.Failed, []), TestContext.Current.CancellationToken);

        await _first.Received().Publish(
            Arg.Is<WorkflowReport>(r => r.Title == "Test" && !r.Succeeded && r.Sections.Count == 1),
            TestContext.Current.CancellationToken);
        await _second.Received().Publish(Arg.Any<WorkflowReport>(), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task OnWorkflowCompleted_TellsTheSinksWhereARunStoppedEarly()
    {
        var stopped = new StepOutcome(Step.FromType<FirstStep>(), StepResult.NothingToDo);

        await Publisher().OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, [stopped]), TestContext.Current.CancellationToken);

        await _first.Received().Publish(Arg.Is<WorkflowReport>(r => r.StoppedAt == stopped && r.IsSilent), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task AFailingSinkNeverBreaksTheOthers()
    {
        // The publisher owns the resilience, so no sink has to guard its own destination.
        _first.Started(Arg.Any<WorkflowJob>(), Arg.Any<CancellationToken>()).Returns<Task>(_ => throw new InvalidOperationException("boom"));
        _first.Publish(Arg.Any<WorkflowReport>(), Arg.Any<CancellationToken>()).Returns<Task>(_ => throw new InvalidOperationException("boom"));
        var publisher = Publisher();

        await publisher.OnWorkflowStarted(Job, TestContext.Current.CancellationToken);
        await publisher.OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _second.Received().Started(Job, Arg.Any<CancellationToken>());
        await _second.Received().Publish(Arg.Any<WorkflowReport>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OnWorkflowCompleted_TitlesTheReportWithTheRunsSubject()
    {
        await Publisher(job: Job with { Subject = "caddy/infrastructure" })
            .OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _first.Received().Publish(Arg.Is<WorkflowReport>(r => r.Title == "Test · caddy/infrastructure"), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task PublishesTheArtifactsOnlyOnceTheReportsSinksHaveHadTheReport()
    {
        // A report sink may add the report to the artifacts; the order is the publisher's, not the registrations'.
        _second.Publish(Arg.Any<WorkflowReport>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                _artifacts.Add(new PullRequestArtifact(PullRequestArtifactName.From("Report"), "the report"));
                return Task.CompletedTask;
            });

        await Publisher().OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _artifactSink.Received().Publish(
            Arg.Is<IReadOnlyList<PullRequestArtifact>>(a => a.Single().Content == "the report"), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StillPublishesTheStepsArtifactsForAJobThatDoesNotReport()
    {
        _artifacts.Add(new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "All passed."));

        await Publisher(reports: false).OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _first.DidNotReceive().Publish(Arg.Any<WorkflowReport>(), Arg.Any<CancellationToken>());
        await _artifactSink.Received().Publish(Arg.Any<IReadOnlyList<PullRequestArtifact>>(), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandsEveryArtifactSinkWhatTheRunHolds()
    {
        _artifacts.Add(new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "All passed."));

        await Publisher().OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _artifactSink.Received().Publish(
            Arg.Is<IReadOnlyList<PullRequestArtifact>>(a => a.Single().Name.Value == "Tests"), TestContext.Current.CancellationToken);
        await _otherArtifactSink.Received().Publish(Arg.Any<IReadOnlyList<PullRequestArtifact>>(), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task BothersNoArtifactSinkWhenTheRunProducedNothing()
    {
        await Publisher().OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _artifactSink.DidNotReceiveWithAnyArgs().Publish(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task AFailingArtifactSinkNeverBreaksTheOthers()
    {
        _artifacts.Add(new PullRequestArtifact(PullRequestArtifactName.From("Tests"), "All passed."));
        _artifactSink.Publish(default!, TestContext.Current.CancellationToken)
            .ReturnsForAnyArgs<Task>(_ => throw new InvalidOperationException("boom"));

        await Publisher().OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _otherArtifactSink.Received().Publish(Arg.Any<IReadOnlyList<PullRequestArtifact>>(), TestContext.Current.CancellationToken);
    }

    private WorkflowReportPublisher Publisher(IWorkflowReport? report = null, bool reports = true, WorkflowJob? job = null) =>
        new(
            new TestJob(reports: reports),
            job ?? Job,
            Substitute.For<IWorkflowLog>(),
            new RunContext { Title = "Test" },
            report ?? new WorkflowReportBuilder(),
            _artifacts,
            [_first, _second],
            [_artifactSink, _otherArtifactSink]);

    [Fact]
    public async Task PublishesNothingForAJobThatDoesNotReport()
    {
        // Setting a repository up has nothing to report, so no sink hears of it.
        var publisher = Publisher(reports: false);

        await publisher.OnWorkflowStarted(Job, TestContext.Current.CancellationToken);
        await publisher.OnWorkflowCompleted(new WorkflowResult(ExitCode.Success, []), TestContext.Current.CancellationToken);

        await _first.DidNotReceive().Started(Arg.Any<WorkflowJob>(), Arg.Any<CancellationToken>());
        await _first.DidNotReceive().Publish(Arg.Any<WorkflowReport>(), Arg.Any<CancellationToken>());
    }
}
