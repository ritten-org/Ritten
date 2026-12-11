namespace Ritten.Docker;

/// <summary>
/// A service volume mount, resolved by compose.
/// </summary>
/// <param name="Type"><c>bind</c>, <c>volume</c>, <c>tmpfs</c>, or another compose names.</param>
/// <param name="Source">A bind's absolute host path, or a volume's name; null for a mount with none, a tmpfs.</param>
/// <param name="Target">Where it appears inside the container.</param>
/// <param name="ReadOnly">Whether the container may write to it.</param>
public sealed record ComposeVolume(string Type, string? Source, string Target, bool ReadOnly = false)
{
    /// <summary>
    /// Whether it binds a host path into the container.
    /// </summary>
    public bool IsBind => Type == "bind";
}
