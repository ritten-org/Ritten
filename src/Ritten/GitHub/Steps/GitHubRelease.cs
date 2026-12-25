using Ritten.Changelogs;
using Ritten.Contracts;
using Ritten.DotNet;
using Ritten.Releases;
using Ritten.Reporting;

namespace Ritten.GitHub.Steps;

/// <summary>
/// Creates the GitHub release for the version being shipped, with its changelog entry as the notes and any
/// packages the job packed attached. Prereleases are skipped. A release a previous run already created is kept, and
/// given any package it lacks.
/// </summary>
/// <param name="log">The workflow log.</param>
/// <param name="releases">The GitHub release service.</param>
/// <param name="changelogs">The changelog client.</param>
[Step("gh release create", StepKind.Publish)]
public class GitHubRelease(
    IWorkflowLog log,
    IGitHubReleaseService releases,
    IChangelog changelogs
)
{
    /// <summary>
    /// Creates the GitHub release and attaches any packages to it.
    /// </summary>
    /// <param name="release">How the project releases, including how its tags are named.</param>
    /// <param name="project">The project being released.</param>
    /// <param name="changelog">The validated changelog the release notes come from.</param>
    /// <param name="releaseState">The release state, used to keep a backport from being marked latest.</param>
    /// <param name="packed">The packages to attach, when the job packed any (see <see cref="Ritten.DotNet.Steps.DotnetPack"/>).</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    public async Task<StepResult> Run(ReleaseSettings release, Project project, Changelog changelog, ReleaseState releaseState, PackResult? packed, CancellationToken cancellationToken = default)
    {
        if (project.IsPrerelease)
        {
            log.Skipped($"Skipping GitHub Release for prerelease version {project.Version}; tag has still been pushed.");
            return StepResult.Successful;
        }

        if (RepositoryPath.Parse(project.Repository) is not { } repository)
        {
            return StepResult.Failed("The GitHub repository can't be determined. Set `repository` in ritten.json, or `RepositoryUrl` in the project file.");
        }

        var tag = $"{release.TagPrefix}{project.Version}";

        // A failed deploy may have already created the release; rerunning should carry on, not crash.
        if (await releases.Exists(repository, tag, cancellationToken))
        {
            log.Skipped($"GitHub Release {tag} already exists; not creating it again.");
            await Attach(repository, tag, packed, cancellationToken);
            return StepResult.Successful;
        }

        if (changelog.Entry(project.Version) is not { } entry)
        {
            return StepResult.Failed($"No changelog entry found for version {project.Version}.");
        }

        // A backport must not displace the repository's real latest release.
        var makeLatest = releaseState.LatestVersion is null || project.Version > releaseState.LatestVersion;

        await releases.Create(repository, tag, tag, changelogs.RenderEntry(entry), makeLatest, cancellationToken);
        await Attach(repository, tag, packed, cancellationToken);
        return StepResult.Successful;
    }

    private async Task Attach(RepositoryPath repository, string tag, PackResult? packed, CancellationToken cancellationToken)
    {
        if (packed is not null)
        {
            await releases.Attach(repository, tag, packed.Packages, cancellationToken);
        }
    }
}
