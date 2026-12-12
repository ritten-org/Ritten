using Microsoft.Extensions.DependencyInjection;
using Ritten.Engine;

namespace Ritten.Npm;

/// <summary>
/// Registers the npm domain.
/// </summary>
public static class WorkflowBuilderExtensions
{
    extension(IWorkflowBuilder builder)
    {
        /// <summary>
        /// Adds the npm client and configuration.
        /// </summary>
        public IWorkflowBuilder AddNpm()
        {
            builder.Services.AddNpm();
            builder.Services.AddOptions<NpmOptions>().Configure(NpmOptions.ConfigureFromEnvironment);
            return builder;
        }
    }
}
