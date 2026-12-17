using SnappyMailKit.Models;

namespace SnappyMailKit.Abstractions;

/// <summary>
/// Pluggable transport contract implemented by email providers (for example Resend, Postmark, MailKit SMTP, or InMemoryCapture).
/// </summary>
public interface ISnappyMailSender
{
    /// <summary>
    /// Gets the unique display and telemetry name of this transport provider.
    /// </summary>
    string ProviderName { get; }

    /// <summary>
    /// Attempts a single delivery of a validated, sanitized message without performing internal retries.
    /// </summary>
    /// <param name="message">The validated, sanitized email message.</param>
    /// <param name="cancellationToken">Cancellation token linked to both caller cancellation and per-attempt timeout.</param>
    /// <returns>The outcome of the single delivery attempt.</returns>
    ValueTask<SnappyMailSendAttemptResult> SendOnceAsync(
        SnappyMailMessage message,
        CancellationToken cancellationToken = default);
}
