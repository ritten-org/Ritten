using Ritten.Contracts;
using Ritten.Reporting;
using Wolfe.Toolbox.Results;

namespace Ritten.DotNet.Steps;

/// <summary>
/// Fails the workflow when <c>dotnet format whitespace</c> would make changes.
/// </summary>
/// <param name="dotnet">The dotnet client.</param>
/// <param name="report">The build report.</param>
[Step("dotnet format --verify-no-changes", StepKind.Check)]
public class DotnetFormatCheck(IDotNet dotnet, IWorkflowReport report)
{
    /// <summary>
    /// Checks the solution's formatting without changing anything.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    public async Task<StepResult> Run(CancellationToken cancellationToken = default)
    {
        var result = await dotnet.Format(new FormatArgs { NoRestore = true, VerifyNoChanges = true }, cancellationToken);
        if (result.Succeeded)
        {
            return StepResult.Successful;
        }

        if (result.UnformattedFiles.Count == 0)
        {
            report.Section(SectionName.Formatting).Failure("`dotnet format --verify-no-changes` failed — check the build logs for details.");
            return StepResult.Failed("Formatting check failed. Re-run with --verbose to see the output.");
        }

        var summary = $"{result.UnformattedFiles.Count} {(result.UnformattedFiles.Count == 1 ? "file isn't" : "files aren't")} formatted — run `dotnet format` and commit the result";
        report.Section(SectionName.Formatting).Failure(
            $"{summary}:\n" + string.Join('\n', result.UnformattedFiles.Select(f => $"- `{f}`")));

        return StepResult.Failed([
            Error.Failure($"{summary}:"),
            .. result.UnformattedFiles.Select(Error.Failure)
        ]);
    }
}
