using Ritten.Contracts.FileSystem;

namespace Ritten.Npm;

/// <summary>
/// A packed tarball from <c>npm pack</c>.
/// </summary>
/// <param name="Name">The package's name, with its scope when it has one.</param>
/// <param name="Version">The version packed.</param>
/// <param name="Tarball">The <c>.tgz</c> file.</param>
public sealed record NpmPackage(string Name, string Version, IFile Tarball);
