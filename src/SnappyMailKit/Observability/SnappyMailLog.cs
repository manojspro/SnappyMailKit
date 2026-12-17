using Microsoft.Extensions.Logging;
using SnappyMailKit.Models;

namespace SnappyMailKit.Observability;

internal static partial class SnappyMailLog
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "Email sent via {Provider} (MessageId: {MessageId}, Attempts: {Attempts}, Redirected: {Redirected}, DurationMs: {DurationMs:F1}).")]
    internal static partial void EmailSent(
        ILogger logger,
        string provider,
        string? messageId,
        int attempts,
        bool redirected,
        double durationMs);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Warning,
        Message = "Email attempt {Attempt} via {Provider} failed ({ErrorKind}: {ErrorMessage}). Retrying in {DelayMs:F0} ms.")]
    internal static partial void RetryingAttempt(
        ILogger logger,
        int attempt,
        string provider,
        SnappyMailErrorKind errorKind,
        string errorMessage,
        double delayMs);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Warning,
        Message = "Provider {FromProvider} exhausted ({ErrorKind}). Failing over to {ToProvider}.")]
    internal static partial void FailingOver(
        ILogger logger,
        string fromProvider,
        SnappyMailErrorKind errorKind,
        string toProvider);

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Warning,
        Message = "Email blocked by SnappyMailKit sandbox: {Reason}.")]
    internal static partial void EmailBlockedBySandbox(
        ILogger logger,
        string reason);

    [LoggerMessage(
        EventId = 1005,
        Level = LogLevel.Information,
        Message = "Email redirected by SnappyMailKit sandbox to {RedirectTarget} (OriginalCount: {OriginalCount}).")]
    internal static partial void EmailRedirectedBySandbox(
        ILogger logger,
        string redirectTarget,
        int originalCount);

    [LoggerMessage(
        EventId = 1006,
        Level = LogLevel.Error,
        Message = "Email delivery failed via {Provider} after {Attempts} attempt(s) ({ErrorKind}: {ErrorMessage}).")]
    internal static partial void EmailFailed(
        ILogger logger,
        string provider,
        int attempts,
        SnappyMailErrorKind errorKind,
        string errorMessage,
        Exception? exception);
}
