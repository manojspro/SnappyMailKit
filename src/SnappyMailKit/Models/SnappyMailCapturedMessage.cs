namespace SnappyMailKit.Models;

/// <summary>
/// Represents an email captured in memory during local development or automated testing.
/// </summary>
public sealed class SnappyMailCapturedMessage
{
    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailCapturedMessage"/>.
    /// </summary>
    /// <param name="messageId">The generated capture message identifier.</param>
    /// <param name="message">The sanitized email message that was captured.</param>
    /// <param name="capturedAt">The UTC timestamp when the message was captured.</param>
    /// <param name="providerName">The capture sender provider name.</param>
    public SnappyMailCapturedMessage(
        string messageId,
        SnappyMailMessage message,
        DateTimeOffset capturedAt,
        string providerName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);

        MessageId = messageId;
        Message = message;
        CapturedAt = capturedAt;
        ProviderName = providerName;
    }

    /// <summary>Gets the generated message identifier.</summary>
    public string MessageId { get; }

    /// <summary>Gets the captured email message.</summary>
    public SnappyMailMessage Message { get; }

    /// <summary>Gets the timestamp when the email was captured.</summary>
    public DateTimeOffset CapturedAt { get; }

    /// <summary>Gets the provider name that captured the email.</summary>
    public string ProviderName { get; }
}
