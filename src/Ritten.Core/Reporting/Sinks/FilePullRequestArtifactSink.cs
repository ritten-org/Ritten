using Ritten.Contracts;
using Ritten.Contracts.FileSystem;

namespace Ritten.Reporting.Sinks;

/// <summary>
/// Writes each artifact to a file of its own.
/// </summary>
/// <param name="log">The workflow log.</param>
/// <param name="fileSystem">The file system.</param>
internal class FilePullRequestArtifactSink(IWorkflowLog log, IFileSystem fileSystem) : IPullRequestArtifactSink
{
    /// <summary>
    /// The directory under the artifacts directory the files are written to.
    /// </summary>
    internal const string DirectoryName = "pr";

    private IDirectory Directory => fileSystem.Artifacts.GetDirectory(DirectoryName);

    /// <inheritdoc />
    public async Task Publish(IReadOnlyList<PullRequestArtifact> artifacts, CancellationToken ct = default)
    {
        Directory.Create();
        foreach (var artifact in artifacts)
        {
            var file = Directory.GetFile($"{artifact.Name.Slug}{Extension(artifact.Format)}");
            await file.WriteAllText(artifact.Content, ct: ct);
            log.Detail($"Wrote the {artifact.Name} artifact to {fileSystem.ProjectRoot.RelativePath(file)}.");
        }
    }

    private static string Extension(PullRequestArtifactFormat format) => format switch
    {
        PullRequestArtifactFormat.Html => ".html",
        PullRequestArtifactFormat.Markdown => ".md",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };
}
