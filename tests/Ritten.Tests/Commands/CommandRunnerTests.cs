using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Ritten.Commands;
using Ritten.Contracts.FileSystem;
using Ritten.Reporting;
using Ritten.Tests.Support;

namespace Ritten.Tests.Commands;

public class CommandRunnerTests
{
    [Fact]
    public async Task Run_CapturesStandardOutput()
    {
        var result = await Runner().Run(Shell("printf 'one\ntwo\n'"), TestContext.Current.CancellationToken);

        result.ExitCode.Value.ShouldBe(0);
        result.IsSuccess.ShouldBeTrue();
        result.StandardOutput.ShouldBe("one\ntwo\n");
    }

    [Fact]
    public async Task Run_CapturesStandardError()
    {
        var result = await Runner().Run(Shell("echo oops >&2"), TestContext.Current.CancellationToken);

        result.StandardError.ShouldBe("oops\n");
    }

    [Fact]
    public async Task Run_ShowsOutputByDefault()
    {
        // The tool's output is the step's story: a six-minute test run should narrate itself.
        var log = Substitute.For<IWorkflowLog>();
        var result = await Runner(log).Run(Shell("echo narrating"), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        log.Received().Log(WorkflowLogLevel.Detail, "narrating");
    }

    [Fact]
    public async Task Run_KeepsQuietedOutputToVerbose()
    {
        var log = Substitute.For<IWorkflowLog>();
        var result = await Runner(log).Run(Shell("echo probing").QuietOutput(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        log.Received().Log(WorkflowLogLevel.Verbose, "probing");
        log.DidNotReceive().Log(WorkflowLogLevel.Detail, "probing");
    }

    [Fact]
    public async Task Run_ReturnsANonZeroExitCodeWithoutThrowing()
    {
        var result = await Runner().Run(Shell("exit 4"), TestContext.Current.CancellationToken);

        result.ExitCode.Value.ShouldBe(4);
        result.IsError.ShouldBeTrue();
    }

    [Fact]
    public async Task Run_ThrowsWhenTheCommandOptsIn()
    {
        var command = Shell("echo boom >&2; exit 1").ThrowOnError();

        var exception = await Should.ThrowAsync<CommandFailedException>(() => Runner().Run(command, TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("exited with code 1");
        exception.Message.ShouldContain("boom");
        exception.Result.ExitCode.Value.ShouldBe(1);
    }

    [Fact]
    public async Task Run_FallsBackToStandardOutputInTheFailureMessage()
    {
        // dotnet and MSBuild report their errors on stdout, leaving stderr empty.
        var command = Shell("echo 'error NU1903: known vulnerability'; exit 1").ThrowOnError();

        var exception = await Should.ThrowAsync<CommandFailedException>(() => Runner().Run(command, TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("exited with code 1");
        exception.Message.ShouldContain("NU1903");
    }

    [Fact]
    public async Task Run_OmitsRedactedOutputFromTheFailureMessage()
    {
        var command = Shell("echo boom >&2; exit 1").RedactOutput().ThrowOnError();

        var exception = await Should.ThrowAsync<CommandFailedException>(() => Runner().Run(command, TestContext.Current.CancellationToken));

        exception.Message.ShouldNotContain("boom");
        exception.Result.StandardError.ShouldContain("boom");
    }

    [Fact]
    public async Task Run_PipesStandardInput()
    {
        var result = await Runner().Run(Command.Create("cat").WithInput("hello"), TestContext.Current.CancellationToken);

        result.StandardOutput.ShouldBe("hello\n");
    }

    [Fact]
    public async Task Run_PassesEnvironmentVariables()
    {
        var command = Shell("printf '%s\n' \"$WOLFE_HAMELIN_TEST\"")
            .WithEnvironmentVariables(EnvironmentVariables.From(new Dictionary<string, string> { ["WOLFE_HAMELIN_TEST"] = "abc" }));

        var result = await Runner().Run(command, TestContext.Current.CancellationToken);

        result.StandardOutput.ShouldBe("abc\n");
    }

    [Fact]
    public async Task Run_ResolvesTheWorkingDirectoryAgainstTheWorkflowDirectory()
    {
        using var root = TempDirectory.Create();
        Directory.CreateDirectory(Path.Combine(root.Path, "sub"));

        var result = await Runner(root.Path).Run(Shell("pwd").InDirectory("sub"), TestContext.Current.CancellationToken);

        result.StandardOutput.TrimEnd('\n').ShouldEndWith(Path.Combine("sub"));
    }

    [Fact]
    public async Task Run_TracesTheCommandUnderWhatRanIt_NamingOnlyItsExecutable()
    {
        using var traces = new TraceCollector();
        using var step = new Activity("step").Start();

        await Runner().Run(Shell("exit 3"), TestContext.Current.CancellationToken);

        var span = traces.Trace(step.TraceId).ShouldHaveSingleItem();
        span.ParentSpanId.ShouldBe(step.SpanId);
        span.DisplayName.ShouldBe("sh");
        span.GetTagItem("process.executable.name").ShouldBe("sh");
        span.GetTagItem("process.exit.code").ShouldBe(3);
        // An exit code is the caller's to judge: some commands answer a question with it.
        span.Status.ShouldBe(ActivityStatusCode.Unset);
        span.TagObjects.ShouldNotContain(tag => tag.Value is string && ((string)tag.Value).Contains("exit 3"));
    }

    [Fact]
    public async Task Run_MarksTheSpanOfACommandThatFailedTheCaller()
    {
        using var traces = new TraceCollector();
        using var step = new Activity("step").Start();

        await Should.ThrowAsync<CommandFailedException>(() =>
            Runner().Run(Shell("exit 4").ThrowOnError(), TestContext.Current.CancellationToken));

        var span = traces.Trace(step.TraceId).ShouldHaveSingleItem();
        span.GetTagItem("process.exit.code").ShouldBe(4);
        span.Status.ShouldBe(ActivityStatusCode.Error);
    }

    [Fact]
    public async Task Run_WithoutARun_RunsInTheProcessDirectory()
    {
        // Outside a workflow run there is no project, so a command that names no directory runs where the host does.
        var runner = new CommandRunner(Substitute.For<IWorkflowLog>(), NullLogger<CommandRunner>.Instance);

        var result = await runner.Run(Shell("pwd").QuietOutput(), TestContext.Current.CancellationToken);

        result.StandardOutput.Trim().ShouldEndWith(Path.GetFileName(Environment.CurrentDirectory.TrimEnd('/')));
    }

    [Fact]
    public async Task Run_RecordsTheCommandAsADiagnostic_WithoutItsArguments()
    {
        // The host's logging hears what ran and how it ended; arguments can carry secrets, so they never reach it.
        var logger = new ListLogger();
        var runner = new CommandRunner(Substitute.For<IWorkflowLog>(), logger);

        await runner.Run(Shell("exit 3").QuietOutput(), TestContext.Current.CancellationToken);

        logger.Messages.ShouldBe(["Running sh in " + Environment.CurrentDirectory + ".", "sh exited with code 3."]);
        logger.Messages.ShouldAllBe(message => !message.Contains("exit 3"));
    }

    [Fact]
    public async Task AddCommandRunner_RunsCommandsForAHostWithNoWorkflowRun()
    {
        // Registered on any host's services, the runner narrates nothing and needs nothing a run provides.
        var services = new ServiceCollection().AddCommandRunner().BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<ICommandRunner>().Run(Shell("echo hi").QuietOutput(), TestContext.Current.CancellationToken);

        result.StandardOutput.Trim().ShouldBe("hi");
    }

    [Fact]
    public async Task Run_TellsACancelledCommandToStop_AndWaitsForItToPutBackWhatItChanged()
    {
        using var root = TempDirectory.Create();
        var log = Substitute.For<IWorkflowLog>();
        using var cancelled = CancelOnceStarted(log);
        var command = Shell("trap 'sleep 0.3; echo restored; touch restored; exit 0' TERM; echo started; while :; do sleep 0.05; done");

        await Should.ThrowAsync<OperationCanceledException>(() => Runner(log, root.Path).Run(command, cancelled.Token));

        File.Exists(Path.Combine(root.Path, "restored")).ShouldBeTrue();
        log.Received().Log(WorkflowLogLevel.Detail, "restored");
    }

    [Fact]
    public async Task Run_WaitsForWhatACancelledCommandStarted_WhenTheCommandDoesNot()
    {
        // As `dotnet` runs a local tool: it ends as soon as it is told to, and neither tells the tool nor waits for it.
        using var root = TempDirectory.Create();
        var log = Substitute.For<IWorkflowLog>();
        using var cancelled = CancelOnceStarted(log);
        await File.WriteAllTextAsync(
            Path.Combine(root.Path, "tool.sh"),
            "trap 'sleep 0.3; touch restored; exit 0' TERM; echo started; while :; do sleep 0.05; done",
            TestContext.Current.CancellationToken);

        await Should.ThrowAsync<OperationCanceledException>(() => Runner(log, root.Path).Run(Shell("/bin/sh tool.sh & wait"), cancelled.Token));

        File.Exists(Path.Combine(root.Path, "restored")).ShouldBeTrue();
    }

    [Fact]
    public async Task Run_KillsACancelledCommandThatDoesNotStopInTime_WithWhatItStarted()
    {
        using var root = TempDirectory.Create();
        var log = Substitute.For<IWorkflowLog>();
        using var cancelled = CancelOnceStarted(log);
        var command = Shell("trap '' TERM; sleep 60 & echo $! > child; echo started; wait").WithStopTimeout(TimeSpan.FromMilliseconds(200));

        await Should.ThrowAsync<OperationCanceledException>(() => Runner(log, root.Path).Run(command, cancelled.Token));

        var child = int.Parse(await File.ReadAllTextAsync(Path.Combine(root.Path, "child"), TestContext.Current.CancellationToken));
        await ShouldEnd(child);
    }

    [Fact]
    public async Task Run_KillsACancelledCommandWithNoTimeToStopAtOnce()
    {
        using var root = TempDirectory.Create();
        var log = Substitute.For<IWorkflowLog>();
        using var cancelled = CancelOnceStarted(log);
        var command = Shell("trap 'touch told; exit 0' TERM; echo started; while :; do sleep 0.05; done").WithStopTimeout(TimeSpan.Zero);

        await Should.ThrowAsync<OperationCanceledException>(() => Runner(log, root.Path).Run(command, cancelled.Token));

        File.Exists(Path.Combine(root.Path, "told")).ShouldBeFalse();
    }

    [Fact]
    public async Task Run_StopsACommandCancelledWhileItsInputIsWritten()
    {
        using var root = TempDirectory.Create();
        var log = Substitute.For<IWorkflowLog>();
        using var cancelled = CancelOnceStarted(log);

        // More than a pipe holds, and nothing reads it: the write is still going when the run is cancelled.
        var command = Shell("trap 'touch told; exit 0' TERM; echo started; while :; do sleep 0.05; done").WithInput(new string('x', 1_000_000));

        await Should.ThrowAsync<OperationCanceledException>(() => Runner(log, root.Path).Run(command, cancelled.Token));

        File.Exists(Path.Combine(root.Path, "told")).ShouldBeTrue();
    }

    [Fact]
    public async Task Run_StartsNothingOnceCancelled()
    {
        using var root = TempDirectory.Create();

        await Should.ThrowAsync<OperationCanceledException>(() => Runner(root.Path).Run(Shell("touch ran"), new CancellationToken(canceled: true)));

        File.Exists(Path.Combine(root.Path, "ran")).ShouldBeFalse();
    }

    [Fact]
    public void WithStopTimeout_RefusesATimeBelowZero() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Shell("true").WithStopTimeout(TimeSpan.FromSeconds(-1)));

    // Cancelled by the command's own word that it has started, by when its trap is set.
    private static CancellationTokenSource CancelOnceStarted(IWorkflowLog log)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        log.When(narrative => narrative.Log(WorkflowLogLevel.Detail, "started")).Do(_ => source.CancelAsync());
        return source;
    }

    private static async Task ShouldEnd(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            await process.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
        catch (ArgumentException)
        {
            // Gone already.
        }
    }

    private sealed class ListLogger : ILogger<CommandRunner>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }

    private static CommandRunner Runner(string? currentDirectory = null) =>
        Runner(Substitute.For<IWorkflowLog>(), currentDirectory);

    private static CommandRunner Runner(IWorkflowLog log, string? currentDirectory = null)
    {
        var fileSystem = Substitute.For<IFileSystem>();
        fileSystem.ProjectRoot.AbsolutePath.Returns(currentDirectory ?? Path.GetTempPath());
        return new CommandRunner(log, NullLogger<CommandRunner>.Instance, fileSystem);
    }

    private static Command Shell(string script) => Command.Create("/bin/sh").WithArguments("-c", script);

    private sealed class TempDirectory : IDisposable
    {
        public required string Path { get; init; }

        public static TempDirectory Create() =>
            new() { Path = Directory.CreateTempSubdirectory("ritten-tests-").FullName };

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
