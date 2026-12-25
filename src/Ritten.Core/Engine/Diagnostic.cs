using Wolfe.Toolbox.Results;

namespace Ritten.Engine;

/// <summary>
/// An <see cref="Error"/> with more to show whoever has to fix it than its message.
/// </summary>
/// <param name="Kind">What kind of error it is.</param>
/// <param name="Message">A message describing what was wrong.</param>
public sealed record Diagnostic(ErrorKind Kind, string Message) : Error(Kind, Message)
{
    /// <summary>
    /// The exception behind the failure, when there was one.
    /// </summary>
    public Exception? Cause { get; init; }

    /// <summary>
    /// Content the reader is meant to copy.
    /// </summary>
    public string? Verbatim { get; init; }

    /// <summary>
    /// The operation failed for another reason.
    /// </summary>
    /// <param name="message">A message describing what was wrong.</param>
    /// <param name="cause">The exception behind the failure, when there was one.</param>
    /// <param name="verbatim">Content the reader is meant to copy.</param>
    public static Diagnostic Failure(string message, Exception? cause = null, string? verbatim = null) => new(ErrorKind.Failure, message) { Cause = cause, Verbatim = verbatim };

    /// <summary>
    /// The request is malformed or failed validation.
    /// </summary>
    /// <param name="message">A message describing what was wrong.</param>
    /// <param name="cause">The exception behind the failure, when there was one.</param>
    /// <param name="verbatim">Content the reader is meant to copy.</param>
    public static Diagnostic Invalid(string message, Exception? cause = null, string? verbatim = null) => new(ErrorKind.Invalid, message) { Cause = cause, Verbatim = verbatim };

    /// <summary>
    /// The caller has not proved who they are, or their proof is no longer accepted.
    /// </summary>
    /// <param name="message">A message describing what was wrong.</param>
    /// <param name="cause">The exception behind the failure, when there was one.</param>
    /// <param name="verbatim">Content the reader is meant to copy.</param>
    public static Diagnostic Unauthenticated(string message, Exception? cause = null, string? verbatim = null) => new(ErrorKind.Unauthenticated, message) { Cause = cause, Verbatim = verbatim };

    /// <summary>
    /// The caller is authenticated, but does not have permission to perform this action.
    /// </summary>
    /// <param name="message">A message describing what was wrong.</param>
    /// <param name="cause">The exception behind the failure, when there was one.</param>
    /// <param name="verbatim">Content the reader is meant to copy.</param>
    public static Diagnostic Forbidden(string message, Exception? cause = null, string? verbatim = null) => new(ErrorKind.Forbidden, message) { Cause = cause, Verbatim = verbatim };

    /// <summary>
    /// Some needed thing does not exist.
    /// </summary>
    /// <param name="message">A message describing what was wrong.</param>
    /// <param name="cause">The exception behind the failure, when there was one.</param>
    /// <param name="verbatim">Content the reader is meant to copy.</param>
    public static Diagnostic NotFound(string message, Exception? cause = null, string? verbatim = null) => new(ErrorKind.NotFound, message) { Cause = cause, Verbatim = verbatim };

    /// <summary>
    /// The current state of things does not allow the operation, though a later state might.
    /// </summary>
    /// <param name="message">A message describing what was wrong.</param>
    /// <param name="cause">The exception behind the failure, when there was one.</param>
    /// <param name="verbatim">Content the reader is meant to copy.</param>
    public static Diagnostic Conflict(string message, Exception? cause = null, string? verbatim = null) => new(ErrorKind.Conflict, message) { Cause = cause, Verbatim = verbatim };

    /// <summary>
    /// Something the operation depends on cannot be reached, or did not answer in time.
    /// </summary>
    /// <param name="message">A message describing what was wrong.</param>
    /// <param name="cause">The exception behind the failure, when there was one.</param>
    /// <param name="verbatim">Content the reader is meant to copy.</param>
    public static Diagnostic Unavailable(string message, Exception? cause = null, string? verbatim = null) => new(ErrorKind.Unavailable, message) { Cause = cause, Verbatim = verbatim };
}
