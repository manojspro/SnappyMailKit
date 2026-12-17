namespace SnappyMailKit.Models;

/// <summary>
/// Exception thrown by <c>SendOrThrowAsync</c> when an email cannot be delivered.
/// </summary>
public sealed class SnappyMailSendException : Exception
{
    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailSendException"/>.
    /// </summary>
    public SnappyMailSendException()
        : base("Failed to send email.")
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailSendException"/> with a message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public SnappyMailSendException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailSendException"/> with a message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying exception.</param>
    public SnappyMailSendException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailSendException"/> from a failed <see cref="SnappyMailResult"/>.
    /// </summary>
    /// <param name="result">The failed send result.</param>
    public SnappyMailSendException(SnappyMailResult result)
        : base(BuildMessage(result), result?.Error?.Exception)
    {
        ArgumentNullException.ThrowIfNull(result);
        Result = result;
    }

    /// <summary>
    /// Gets the failed <see cref="SnappyMailResult"/> that caused this exception, if available.
    /// </summary>
    public SnappyMailResult? Result { get; }

    private static string BuildMessage(SnappyMailResult? result)
    {
        if (result is null)
        {
            return "Failed to send email.";
        }

        string kind = result.Error?.Kind.ToString() ?? "Unknown";
        string detail = result.Error?.Message ?? "Unknown failure.";
        return $"Email delivery failed via '{result.ProviderName}' ({kind}): {detail}";
    }
}
