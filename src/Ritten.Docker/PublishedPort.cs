namespace Ritten.Docker;

/// <summary>
/// Where on its host a container's port is published.
/// </summary>
/// <param name="Address">The host address it is published on: <c>127.0.0.1</c>, <c>::</c>.</param>
/// <param name="Port">The host's port, which Docker assigned unless the publish named one.</param>
public sealed record PublishedPort(string Address, int Port);
