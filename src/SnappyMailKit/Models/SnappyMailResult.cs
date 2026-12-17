namespace SnappyMailKit.Models;

/// <summary>
/// Represents the non-throwing final receipt of an email send operation.
/// </summary>
public sealed class SnappyMailResult
{
    private SnappyMailResult(
        bool isSuccess,
        string? messageId,
        string providerName,
        int attemptsMade,
        bool wasRedirected,
        bool wasBlocked,
        bool failoverUsed,
        TimeSpan duration,
        SnappyMailError? error)
    {
        IsSuccess = isSuccess;
        MessageId = messageId;
        ProviderName = providerName;
        AttemptsMade = attemptsMade;
        WasRedirected = wasRedirected;
        WasBlocked = wasBlocked;
        FailoverUsed = failoverUsed;
        Duration = duration;
        Error = error;
    }

    /// <summary>Gets a value indicating whether the email was successfully accepted for delivery.</summary>
    public bool IsSuccess { get; }

    /// <summary>Gets the provider-assigned message identifier on success.</summary>
    public string? MessageId { get; }

    /// <summary>Gets the name of the provider that delivered or last attempted the email.</summary>
    public string ProviderName { get; }

    /// <summary>Gets the total number of transport attempts executed across all providers.</summary>
    public int AttemptsMade { get; }

    /// <summary>Gets a value indicating whether the AI-era sandbox redirected recipients to <c>RedirectAllTo</c>.</summary>
    public bool WasRedirected { get; }

    /// <summary>Gets a value indicating whether the AI-era sandbox blocked the message before sending.</summary>
    public bool WasBlocked { get; }

    /// <summary>Gets a value indicating whether a fallback provider succeeded after a primary provider failed.</summary>
    public bool FailoverUsed { get; }

    /// <summary>Gets the total elapsed wall-clock duration of the send pipeline.</summary>
    public TimeSpan Duration { get; }

    /// <summary>Gets the structured error when <see cref="IsSuccess"/> is <see langword="false"/>.</summary>
    public SnappyMailError? Error { get; }

    /// <summary>
    /// Creates a successful <see cref="SnappyMailResult"/>.
    /// </summary>
    /// <param name="providerName">The provider that accepted the email.</param>
    /// <param name="messageId">Optional provider message identifier.</param>
    /// <param name="attemptsMade">Total attempts executed.</param>
    /// <param name="wasRedirected">Whether recipients were redirected by the sandbox.</param>
    /// <param name="failoverUsed">Whether a fallback provider was used.</param>
    /// <param name="duration">Elapsed duration.</param>
    /// <returns>A successful result receipt.</returns>
    public static SnappyMailResult Succeeded(
        string providerName,
        string? messageId,
        int attemptsMade,
        bool wasRedirected,
        bool failoverUsed,
        TimeSpan duration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);
        return new SnappyMailResult(
            isSuccess: true,
            messageId: messageId,
            providerName: providerName,
            attemptsMade: attemptsMade,
            wasRedirected: wasRedirected,
            wasBlocked: false,
            failoverUsed: failoverUsed,
            duration: duration,
            error: null);
    }

    /// <summary>
    /// Creates a failed <see cref="SnappyMailResult"/>.
    /// </summary>
    /// <param name="providerName">The provider or pipeline stage that produced the error.</param>
    /// <param name="error">The structured error details.</param>
    /// <param name="attemptsMade">Total attempts executed.</param>
    /// <param name="wasRedirected">Whether recipients were redirected before failing.</param>
    /// <param name="wasBlocked">Whether the sandbox blocked the send.</param>
    /// <param name="failoverUsed">Whether failover was triggered prior to failing.</param>
    /// <param name="duration">Elapsed duration.</param>
    /// <returns>A failed result receipt.</returns>
    public static SnappyMailResult Failed(
        string providerName,
        SnappyMailError error,
        int attemptsMade,
        bool wasRedirected,
        bool wasBlocked,
        bool failoverUsed,
        TimeSpan duration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);
        ArgumentNullException.ThrowIfNull(error);
        return new SnappyMailResult(
            isSuccess: false,
            messageId: null,
            providerName: providerName,
            attemptsMade: attemptsMade,
            wasRedirected: wasRedirected,
            wasBlocked: wasBlocked,
            failoverUsed: failoverUsed,
            duration: duration,
            error: error);
    }
}
