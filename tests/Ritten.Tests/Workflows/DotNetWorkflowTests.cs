using Ritten.Tests.Support;
using Ritten.Workflows.DotNet;
using Wolfe.Toolbox.Results;

namespace Ritten.Tests.Workflows;

/// <summary>
/// The dotnet workflow ships nothing, so it offers no status or deploy and none of its jobs need
/// any configuration. These tests pin that shape.
/// </summary>
public class DotNetWorkflowTests
{
    [Fact]
    public void OffersInitBuildAndCheck()
    {
        new DotNetWorkflow().Jobs.Select(j => j.Name).ShouldBe(["init", "build", "check"]);
    }

    [Theory]
    [InlineData("init")]
    [InlineData("build")]
    [InlineData("check")]
    public void EveryJobTheCliOffers_BuildsWithoutAnySettings(string job)
    {
        // Also exercises ValidateOnBuild, so a job whose steps have an unsatisfiable dependency fails here.
        var result = Build(job, "{}");

        result.IsSuccess.ShouldBeTrue();
    }

    private static Result<object> Build(string job, string settings) => ShippedWorkflow.ReadArguments("dotnet", job, settings);
}
