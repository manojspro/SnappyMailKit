namespace SnappyMailKit.Models;

/// <summary>
/// Represents an immutable, thread-safe email message ready for validation and delivery.
/// </summary>
public sealed class SnappyMailMessage
{
    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailMessage"/>.
    /// </summary>
    /// <param name="from">The sender address (falls back to configured <c>DefaultFrom</c> if null).</param>
    /// <param name="to">Primary recipients.</param>
    /// <param name="cc">Carbon-copy recipients.</param>
    /// <param name="bcc">Blind carbon-copy recipients.</param>
    /// <param name="replyTo">Reply-To addresses.</param>
    /// <param name="subject">The email subject line.</param>
    /// <param name="htmlBody">Optional HTML body content.</param>
    /// <param name="textBody">Optional plain-text body content.</param>
    /// <param name="priority">Delivery priority.</param>
    /// <param name="headers">Custom MIME/HTTP headers.</param>
    /// <param name="tags">Optional categorization tags.</param>
    /// <param name="attachments">Regular and inline attachments.</param>
    /// <param name="timeoutOverride">Optional per-message timeout overriding global options.</param>
    public SnappyMailMessage(
        SnappyMailAddress? from,
        IReadOnlyList<SnappyMailAddress> to,
        IReadOnlyList<SnappyMailAddress>? cc = null,
        IReadOnlyList<SnappyMailAddress>? bcc = null,
        IReadOnlyList<SnappyMailAddress>? replyTo = null,
        string? subject = null,
        string? htmlBody = null,
        string? textBody = null,
        SnappyMailPriority priority = SnappyMailPriority.Normal,
        IReadOnlyDictionary<string, string>? headers = null,
        IReadOnlyList<string>? tags = null,
        IReadOnlyList<SnappyMailAttachment>? attachments = null,
        TimeSpan? timeoutOverride = null)
    {
        ArgumentNullException.ThrowIfNull(to);

        From = from;
        To = to;
        Cc = cc ?? [];
        Bcc = bcc ?? [];
        ReplyTo = replyTo ?? [];
        Subject = subject ?? string.Empty;
        HtmlBody = htmlBody;
        TextBody = textBody;
        Priority = priority;
        Headers = headers ?? EmptyHeaders;
        Tags = tags ?? [];
        Attachments = attachments ?? [];
        TimeoutOverride = timeoutOverride;
    }

    private static readonly IReadOnlyDictionary<string, string> EmptyHeaders =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the sender address, or null if relying on <c>SnappyMailOptions.DefaultFrom</c>.</summary>
    public SnappyMailAddress? From { get; }

    /// <summary>Gets the primary recipients.</summary>
    public IReadOnlyList<SnappyMailAddress> To { get; }

    /// <summary>Gets the CC recipients.</summary>
    public IReadOnlyList<SnappyMailAddress> Cc { get; }

    /// <summary>Gets the BCC recipients.</summary>
    public IReadOnlyList<SnappyMailAddress> Bcc { get; }

    /// <summary>Gets the Reply-To addresses.</summary>
    public IReadOnlyList<SnappyMailAddress> ReplyTo { get; }

    /// <summary>Gets the email subject line.</summary>
    public string Subject { get; }

    /// <summary>Gets the optional HTML body.</summary>
    public string? HtmlBody { get; }

    /// <summary>Gets the optional plain-text body.</summary>
    public string? TextBody { get; }

    /// <summary>Gets the delivery priority.</summary>
    public SnappyMailPriority Priority { get; }

    /// <summary>Gets the custom headers attached to the message.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; }

    /// <summary>Gets the optional categorization tags.</summary>
    public IReadOnlyList<string> Tags { get; }

    /// <summary>Gets the attachments (regular and inline).</summary>
    public IReadOnlyList<SnappyMailAttachment> Attachments { get; }

    /// <summary>Gets the optional per-message timeout override.</summary>
    public TimeSpan? TimeoutOverride { get; }

    /// <summary>
    /// Enumerates all recipients across <see cref="To"/>, <see cref="Cc"/>, and <see cref="Bcc"/>.
    /// </summary>
    /// <returns>All recipient addresses on this message.</returns>
    public IEnumerable<SnappyMailAddress> AllRecipients()
    {
        foreach (SnappyMailAddress addr in To)
        {
            yield return addr;
        }

        foreach (SnappyMailAddress addr in Cc)
        {
            yield return addr;
        }

        foreach (SnappyMailAddress addr in Bcc)
        {
            yield return addr;
        }
    }
}
