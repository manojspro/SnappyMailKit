namespace SnappyMailKit.Models;

/// <summary>
/// Represents the outcome of a single transport delivery attempt returned by <see cref="Abstractions.ISnappyMailSender"/>.
/// </summary>
public sealed class SnappyMailSendAttemptResult
{
    private SnappyMailSendAttemptResult(
        bool isSuccess,
        string providerName,
        string? messageId,
        SnappyMailError? error)
    {
        IsSuccess = isSuccess;
        ProviderName = providerName;
        MessageId = messageId;
        Error = error;
    }

    /// <summary>Gets a value indicating whether the attempt succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>Gets the name of the provider that handled the attempt.</summary>
    public string ProviderName { get; }

    /// <summary>Gets the provider-assigned message identifier when successful.</summary>
    public string? MessageId { get; }

    /// <summary>Gets the structured error when the attempt failed.</summary>
    public SnappyMailError? Error { get; }

    /// <summary>
    /// Creates a successful transport attempt result.
    /// </summary>
    /// <param name="providerName">The transport provider name.</param>
    /// <param name="messageId">The message ID returned by the provider.</param>
    /// <returns>A successful <see cref="SnappyMailSendAttemptResult"/>.</returns>
    public static SnappyMailSendAttemptResult Succeeded(string providerName, string? messageId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);
        return new SnappyMailSendAttemptResult(true, providerName, messageId, null);
    }

    /// <summary>
    /// Creates a failed transport attempt result.
    /// </summary>
    /// <param name="providerName">The transport provider name.</param>
    /// <param name="error">The structured failure details.</param>
    /// <returns>A failed <see cref="SnappyMailSendAttemptResult"/>.</returns>
    public static SnappyMailSendAttemptResult Failed(string providerName, SnappyMailError error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);
        ArgumentNullException.ThrowIfNull(error);
        return new SnappyMailSendAttemptResult(false, providerName, null, error);
    }
}
