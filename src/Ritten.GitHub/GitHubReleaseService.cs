using Octokit;
using Ritten.Contracts.FileSystem;
using Ritten.Reporting;

namespace Ritten.GitHub;

internal class GitHubReleaseService(IWorkflowLog log, IGitHubClient client) : IGitHubReleaseService
{
    private const string Uploaded = "uploaded";

    public async Task<bool> Exists(RepositoryPath repository, string tag, CancellationToken cancellationToken = default)
    {
        try
        {
            await client.Repository.Release.Get(repository.Owner, repository.Name, tag);
            return true;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    public async Task Create(RepositoryPath repository, string tag, string title, string notes, bool makeLatest = true, CancellationToken cancellationToken = default)
    {
        await client.Repository.Release.Create(repository.Owner, repository.Name, new NewRelease(tag)
        {
            Name = title,
            Body = notes,
            MakeLatest = makeLatest ? MakeLatestQualifier.True : MakeLatestQualifier.False
        });
        log.Detail($"Created the GitHub release {title} for tag {tag} in {repository}.");
    }

    public async Task Attach(RepositoryPath repository, string tag, IReadOnlyList<IFile> files, CancellationToken cancellationToken = default)
    {
        var release = await client.Repository.Release.Get(repository.Owner, repository.Name, tag);
        var attached = (await client.Repository.Release.GetAllAssets(repository.Owner, repository.Name, release.Id))
            .ToDictionary(asset => asset.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (attached.TryGetValue(file.Name, out var existing))
            {
                if (existing.State == Uploaded)
                {
                    log.Skipped($"{file.Name} is already attached to {tag}.");
                    continue;
                }

                // An upload that was cut short leaves an asset with nothing in it, which holds the name.
                await client.Repository.Release.DeleteAsset(repository.Owner, repository.Name, existing.Id);
            }

            await using var content = file.OpenRead();
            await client.Repository.Release.UploadAsset(release, new ReleaseAssetUpload
            {
                FileName = file.Name,
                ContentType = "application/octet-stream",
                RawData = content
            }, cancellationToken);
            log.Detail($"Attached {file.Name} to {tag}.");
        }
    }
}
