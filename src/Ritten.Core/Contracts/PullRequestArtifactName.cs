using System.Globalization;
using System.Text;
using Wolfe.Toolbox.Results;

namespace Ritten.Contracts;

/// <summary>
/// What a <see cref="PullRequestArtifact"/> is called.
/// </summary>
public sealed record PullRequestArtifactName
{
    private PullRequestArtifactName(string value) => Value = value;

    /// <summary>
    /// The name, normalised.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets the name in a URL-safe format.
    /// </summary>
    public string Slug => string
        .Join('-', new string([.. Value.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ')])
        .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// Parses and returns the artifact name, or an error explaining why it cannot be parsed.
    /// </summary>
    /// <param name="value">The name to normalise.</param>
    public static Result<PullRequestArtifactName> Parse(string value)
    {
        var normalised = Normalize(value);
        if (normalised.Length == 0)
        {
            return Error.Invalid($"'{value}' has no letters or numbers.");
        }

        // A pull request's artifacts are addressed by name or by number in the same place, so a
        // name of digits alone would address whichever artifact has that number.
        if (normalised.All(char.IsAsciiDigit))
        {
            return Error.Invalid($"'{value}' must contain letters.");
        }

        return new PullRequestArtifactName(normalised);
    }

    /// <summary>
    /// Parses the artifact name, throwing an exception when it cannot be parsed.
    /// </summary>
    /// <param name="value">The name to normalize.</param>
    /// <exception cref="ArgumentException">The value has no letters or numbers, or only digits.</exception>
    public static PullRequestArtifactName From(string value)
    {
        var parsed = Parse(value);
        return parsed.IsSuccess ? parsed.Value : throw new ArgumentException(parsed.Errors[0].Message, nameof(value));
    }

    /// <summary>
    /// Normalizes and attaches prefix to the artifact name.
    /// </summary>
    /// <param name="prefix">The prefix to append.</param>
    public PullRequestArtifactName WithPrefix(string prefix) =>
        Normalize(prefix) is { Length: > 0 } normal ? new PullRequestArtifactName($"{normal} - {Value}") : this;

    /// <inheritdoc />
    public bool Equals(PullRequestArtifactName? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Value);

    /// <inheritdoc />
    public override string ToString() => Value;

    private static string Normalize(string value)
    {
        var normalised = new StringBuilder();
        foreach (var c in value)
        {
            var next = IsAllowed(c) ? c : ' ';
            if (next != ' ' || (normalised.Length > 0 && normalised[^1] != ' '))
            {
                normalised.Append(next);
            }
        }

        var text = normalised.ToString();
        var start = 0;
        while (start < text.Length && !char.IsLetterOrDigit(text[start]))
        {
            start++;
        }

        var end = text.Length;
        while (end > start && !char.IsLetterOrDigit(text[end - 1]))
        {
            end--;
        }

        return text[start..end];
    }

    private static bool IsAllowed(char c) =>
        char.IsLetterOrDigit(c)
        || c is '.' or '-' or '_'
        || CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
}
