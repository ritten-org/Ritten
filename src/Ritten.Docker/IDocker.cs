using Ritten.Commands;
using Ritten.Contracts.FileSystem;
using Wolfe.Toolbox.Results;

namespace Ritten.Docker;

/// <summary>
/// Exposes functionality for the Docker daemon the workflow can reach: images, one-shot
/// containers, and compose stacks.
/// </summary>
public interface IDocker : ICommandClient
{
    /// <summary>
    /// Builds the Dockerfile in the given directory into an image with the given tag.
    /// </summary>
    /// <param name="context">The build context, holding the Dockerfile.</param>
    /// <param name="tag">The tag to give the image.</param>
    /// <param name="platform">A target platform such as <c>linux/amd64</c>, when it must differ from the daemon's.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    Task Build(IDirectory context, string tag, string? platform = null, CancellationToken ct = default);

    /// <summary>
    /// Gives an existing image another name.
    /// </summary>
    Task Tag(string source, string target, CancellationToken ct = default);

    /// <summary>
    /// Pushes the given image to its registry.
    /// </summary>
    Task Push(string image, CancellationToken ct = default);

    /// <summary>
    /// Logs the daemon in to a registry. The password reaches docker on its standard input,
    /// never its command line.
    /// </summary>
    Task Login(string registry, string username, string password, CancellationToken ct = default);

    /// <summary>
    /// Runs a container to completion and removes it.
    /// </summary>
    Task Run(ContainerRun run, CancellationToken ct = default);

    /// <summary>
    /// Converges the compose stack in the given project directory: creates or recreates what
    /// the file declares, removes what it no longer does.
    /// </summary>
    /// <param name="project">The directory holding the compose file.</param>
    /// <param name="environment">Values the compose file interpolates, secrets included; they reach compose through its environment.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    Task ComposeUp(IDirectory project, EnvironmentVariables? environment = null, CancellationToken ct = default);

    /// <summary>
    /// Checks that the compose file in the given project directory is one compose can read.
    /// </summary>
    /// <param name="project">The directory holding the compose file.</param>
    /// <param name="environment">Values the compose file interpolates.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns><c>null</c> when the file is valid, otherwise what compose objected to.</returns>
    Task<string?> ComposeValidate(IDirectory project, EnvironmentVariables? environment = null, CancellationToken ct = default);

    /// <summary>
    /// Gets the compose project with its files merged and the environment interpolated.
    /// </summary>
    /// <param name="project">The directory holding the compose file.</param>
    /// <param name="environment">Values the compose file interpolates.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns>The resolved project, or what compose objected to.</returns>
    Task<Result<ComposeProject>> ComposeConfig(IDirectory project, EnvironmentVariables? environment = null, CancellationToken ct = default);

    /// <summary>
    /// Stops and removes the compose stack in the given project directory. Volumes stay.
    /// </summary>
    Task ComposeDown(IDirectory project, CancellationToken ct = default);

    /// <summary>
    /// Stops the compose stack's containers in place.
    /// </summary>
    Task ComposeStop(IDirectory project, CancellationToken ct = default);

    /// <summary>
    /// Starts the compose stack's stopped containers.
    /// </summary>
    Task ComposeStart(IDirectory project, CancellationToken ct = default);

    /// <summary>
    /// Gets the images the compose stack's containers were created from.
    /// </summary>
    /// <param name="project">The directory holding the compose file.</param>
    /// <param name="environment">Values the compose file interpolates.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns>Each image's id, once; none for a stack with no containers.</returns>
    Task<IReadOnlyList<string>> ComposeImages(IDirectory project, EnvironmentVariables? environment = null, CancellationToken ct = default);

    /// <summary>
    /// Removes an image (without forcing).
    /// </summary>
    /// <param name="image">The image's id or name.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns><c>null</c> when the image was removed, otherwise why the daemon kept it.</returns>
    Task<string?> RemoveImage(string image, CancellationToken ct = default);

    /// <summary>
    /// What the daemon knows of a container: the image it was created from and whether it is running.
    /// </summary>
    /// <param name="container">The container's name or id.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns>The container's state, or <c>null</c> when there is no such container.</returns>
    Task<ContainerState?> Inspect(string container, CancellationToken ct = default);

    /// <summary>
    /// Where a container's port is published on its host: each address and the host's port there, as Docker assigned
    /// it to a publish that named none.
    /// </summary>
    /// <param name="container">The container's name or id.</param>
    /// <param name="port">The container's own TCP port: <c>8080</c>.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns>Where it is published, none when it is not, or <c>null</c> when there is no such container.</returns>
    Task<IReadOnlyList<PublishedPort>?> ListPorts(string container, int port, CancellationToken ct = default);

    /// <summary>
    /// Runs a command in a running container.
    /// </summary>
    /// <param name="exec">What to run, and where.</param>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns>What the command printed. One that fails throws.</returns>
    Task<CommandResult> Exec(ContainerExec exec, CancellationToken ct = default);
}
