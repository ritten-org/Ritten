using System.Text.Json;
using System.Text.Json.Nodes;
using Ritten.Contracts.FileSystem;
using Wolfe.Toolbox.Results;

namespace Ritten.Engine;

/// <summary>
/// Reads and writes project files tolerantly.
/// </summary>
internal sealed class ProjectFileClient : IProjectFiles
{
    private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = false };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <inheritdoc />
    public async Task<Result<ProjectFile>> Read(IFile file, CancellationToken ct = default)
    {
        if (!file.Exists)
        {
            return ProjectFile.Empty;
        }

        using var reader = new StreamReader(file.OpenRead());
        var document = Parse(await reader.ReadToEndAsync(ct));
        return document.IsError
            ? Error.Invalid($"Could not read '{file.Name}': {document.Errors.FirstError.Message}")
            : document;
    }

    /// <inheritdoc />
    public async Task Write(IFile file, ProjectFile document, CancellationToken ct = default)
    {
        await file.WriteAllText(Render(document), ct: ct);
    }

    /// <inheritdoc />
    public Result<ProjectFile> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return ProjectFile.Empty;
        }

        try
        {
            // Anything but an object — a list, a number — is a project file nobody could have
            // meant, so it's refused rather than quietly replaced.
            return JsonNode.Parse(json, NodeOptions, DocumentOptions) is JsonObject root
                ? new ProjectFile(root)
                : Error.Invalid("it isn't an object.");
        }
        catch (JsonException exception)
        {
            return Diagnostic.Invalid(exception.Message, exception);
        }
    }

    /// <inheritdoc />
    public string Render(ProjectFile document) => document.ToString();
}
