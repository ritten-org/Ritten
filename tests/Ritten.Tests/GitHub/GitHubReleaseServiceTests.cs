using System.Net;
using Octokit;
using Ritten.Contracts.FileSystem;
using Ritten.GitHub;
using Ritten.Reporting;

namespace Ritten.Tests.GitHub;

public class GitHubReleaseServiceTests
{
    private static readonly RepositoryPath Repository = new("example", "repo");

    private readonly IGitHubClient _client = Substitute.For<IGitHubClient>();
    private readonly GitHubReleaseService _service;

    public GitHubReleaseServiceTests()
    {
        _service = new GitHubReleaseService(Substitute.For<IWorkflowLog>(), _client);
    }

    [Fact]
    public async Task Exists_IsTrueWhenTheReleaseIsFound()
    {
        (await _service.Exists(Repository, "v1.0.0", TestContext.Current.CancellationToken)).ShouldBeTrue();

        await _client.Repository.Release.Received().Get("example", "repo", "v1.0.0");
    }

    [Fact]
    public async Task Exists_IsFalseWhenTheReleaseIsNotFound()
    {
        _client.Repository.Release.Get("example", "repo", "v1.0.0")
            .Returns<Release>(_ => throw new NotFoundException("missing", HttpStatusCode.NotFound));

        (await _service.Exists(Repository, "v1.0.0", TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task Create_CreatesTheReleaseForTheTag()
    {
        await _service.Create(Repository, "v1.0.0", "v1.0.0", "The notes.", cancellationToken: TestContext.Current.CancellationToken);

        await _client.Repository.Release.Received().Create("example", "repo", Arg.Is<NewRelease>(r =>
            r.TagName == "v1.0.0" && r.Name == "v1.0.0" && r.Body == "The notes." && r.MakeLatest == MakeLatestQualifier.True));
    }

    [Fact]
    public async Task Create_LeavesABackportUnmarkedAsLatest()
    {
        await _service.Create(Repository, "v1.0.0", "v1.0.0", "The notes.", makeLatest: false, TestContext.Current.CancellationToken);

        await _client.Repository.Release.Received().Create("example", "repo", Arg.Is<NewRelease>(r =>
            r.MakeLatest == MakeLatestQualifier.False));
    }

    [Fact]
    public async Task Attach_UploadsEachFileUnderItsName()
    {
        HasAssets();

        await _service.Attach(Repository, "v1.0.0", [File("Core.1.0.0.nupkg"), File("Tool.1.0.0.nupkg")], TestContext.Current.CancellationToken);

        await Uploaded("Core.1.0.0.nupkg", 1);
        await Uploaded("Tool.1.0.0.nupkg", 1);
    }

    [Fact]
    public async Task Attach_LeavesAFileTheReleaseAlreadyHas()
    {
        HasAssets(Asset(7, "Core.1.0.0.nupkg", "uploaded"));

        await _service.Attach(Repository, "v1.0.0", [File("Core.1.0.0.nupkg"), File("Tool.1.0.0.nupkg")], TestContext.Current.CancellationToken);

        await Uploaded("Core.1.0.0.nupkg", 0);
        await Uploaded("Tool.1.0.0.nupkg", 1);
        await _client.Repository.Release.DidNotReceiveWithAnyArgs().DeleteAsset(default(string)!, default!, default);
    }

    [Fact]
    public async Task Attach_ReplacesAFileWhoseUploadWasCutShort()
    {
        HasAssets(Asset(7, "Core.1.0.0.nupkg", "starter"));

        await _service.Attach(Repository, "v1.0.0", [File("Core.1.0.0.nupkg")], TestContext.Current.CancellationToken);

        await _client.Repository.Release.Received().DeleteAsset("example", "repo", 7);
        await Uploaded("Core.1.0.0.nupkg", 1);
    }

    private void HasAssets(params ReleaseAsset[] assets)
    {
        _client.Repository.Release.Get("example", "repo", "v1.0.0").Returns(new Release());
        _client.Repository.Release.GetAllAssets("example", "repo", Arg.Any<long>()).Returns(assets);
    }

    private Task Uploaded(string name, int times) => _client.Repository.Release.Received(times)
        .UploadAsset(Arg.Any<Release>(), Arg.Is<ReleaseAssetUpload>(upload => upload.FileName == name), Arg.Any<CancellationToken>());

    private static ReleaseAsset Asset(int id, string name, string state) =>
        new("", id, "", name, "", state, "application/octet-stream", 0, 0, default, default, "", new Author());

    private static IFile File(string name)
    {
        var file = Substitute.For<IFile>();
        file.Name.Returns(name);
        file.OpenRead().Returns(_ => new MemoryStream([1]));
        return file;
    }
}
