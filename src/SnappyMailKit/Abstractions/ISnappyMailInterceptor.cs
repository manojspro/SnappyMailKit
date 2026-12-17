using SnappyMailKit.Models;

namespace SnappyMailKit.Abstractions;

/// <summary>
/// Extensibility middleware hook invoked before and after SnappyMailKit dispatches a message.
/// Enables cross-cutting add-ons such as audit logging, PII redaction, per-tenant quotas, or background queuing.
/// </summary>
public interface ISnappyMailInterceptor
{
    /// <summary>
    /// Invoked after validation and sandboxing, immediately before transport dispatch.
    /// Return the original or transformed <see cref="SnappyMailMessage"/>.
    /// </summary>
    /// <param name="message">The validated and sandboxed message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The message to pass to the next interceptor or transport.</returns>
    ValueTask<SnappyMailMessage> OnSendingAsync(
        SnappyMailMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invoked after the dispatch pipeline completes (whether succeeded, failed, or blocked).
    /// </summary>
    /// <param name="message">The message that was processed.</param>
    /// <param name="result">The final send result.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous post-send work.</returns>
    ValueTask OnSentAsync(
        SnappyMailMessage message,
        SnappyMailResult result,
        CancellationToken cancellationToken = default);
}
