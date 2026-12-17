using System.Net;

namespace SnappyMailKit.Models;

/// <summary>
/// Describes a structured failure produced while validating, sandboxing, or delivering an email.
/// </summary>
public sealed class SnappyMailError
{
    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailError"/>.
    /// </summary>
    /// <param name="kind">The failure classification.</param>
    /// <param name="message">A clear, actionable description of the failure.</param>
    /// <param name="code">An optional machine-readable error code.</param>
    /// <param name="statusCode">An optional HTTP status code returned by an HTTP provider.</param>
    /// <param name="exception">The underlying exception, if one was thrown.</param>
    public SnappyMailError(
        SnappyMailErrorKind kind,
        string message,
        string? code = null,
        HttpStatusCode? statusCode = null,
        Exception? exception = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        Kind = kind;
        Message = message;
        Code = code;
        StatusCode = statusCode;
        Exception = exception;
    }

    /// <summary>Gets the failure category.</summary>
    public SnappyMailErrorKind Kind { get; }

    /// <summary>Gets the human-readable error message.</summary>
    public string Message { get; }

    /// <summary>Gets an optional provider or internal error code.</summary>
    public string? Code { get; }

    /// <summary>Gets an optional HTTP status code from an HTTP email API.</summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>Gets the underlying exception, if available.</summary>
    public Exception? Exception { get; }

    /// <summary>
    /// Gets a value indicating whether retrying this failure on the same provider makes sense.
    /// </summary>
    public bool IsRetryable => Kind is SnappyMailErrorKind.TransientFailure or SnappyMailErrorKind.Timeout;
}
