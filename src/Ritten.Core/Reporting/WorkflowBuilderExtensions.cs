using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ritten.Contracts;
using Ritten.Engine;
using Ritten.Reporting.Sinks;

namespace Ritten.Reporting;

/// <summary>
/// Registers build reporting.
/// </summary>
public static class WorkflowBuilderExtensions
{
    extension(IWorkflowBuilder builder)
    {
        /// <summary>
        /// Registers <see cref="IWorkflowReport"/> and <see cref="IPullRequestArtifacts"/>.
        /// </summary>
        public IWorkflowBuilder AddBuildReporting()
        {
            if (builder.Services.Any(d => d.ServiceType == typeof(BuildReportingMarker)))
            {
                return builder;
            }

            builder.Services.AddSingleton<BuildReportingMarker>();
            builder.Services.AddScoped<IWorkflowReport, WorkflowReportBuilder>();
            builder.Services.AddSingleton<MarkdownReportRenderer>();
            builder.Services.AddScoped<IWorkflowProgress, WorkflowReportPublisher>();
            builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IWorkflowResultSink, FileResultSink>());

            builder.Services.AddOptions<PullRequestArtifactOptions>();
            builder.Services.AddScoped<IPullRequestArtifacts, PullRequestArtifactStore>();
            builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IWorkflowResultSink, PullRequestArtifactWorkflowResultSink>());
            builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IPullRequestArtifactSink, FilePullRequestArtifactSink>());
            return builder;
        }
    }

    // Enumerable registrations are additive, so this one can't use TryAdd. It keys idempotence
    // off a private marker rather than off a service it happens to register, so that a consumer
    // supplying their own implementation can't silently suppress the rest of the block.
    private sealed class BuildReportingMarker;
}
