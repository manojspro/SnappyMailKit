namespace SnappyMailKit.Models;

/// <summary>
/// Categorizes why an email send attempt did not succeed.
/// </summary>
public enum SnappyMailErrorKind
{
    /// <summary>The message failed local validation before any transport was invoked.</summary>
    Validation = 0,

    /// <summary>The message was blocked by the AI-era recipient safety sandbox.</summary>
    SandboxBlocked = 1,

    /// <summary>The send attempt exceeded the configured per-attempt timeout.</summary>
    Timeout = 2,

    /// <summary>A temporary transport failure occurred (for example HTTP 429, 5xx, or network error) and may succeed on retry or failover.</summary>
    TransientFailure = 3,

    /// <summary>A permanent transport rejection occurred (for example HTTP 400, 401, 403, or 422) that will not succeed on retry with the same provider.</summary>
    PermanentFailure = 4,

    /// <summary>The caller cancelled the operation via <see cref="CancellationToken"/>.</summary>
    Cancelled = 5,

    /// <summary>The registered sender is missing required credentials or configuration.</summary>
    ProviderMisconfigured = 6,

    /// <summary>No <see cref="Abstractions.ISnappyMailSender"/> was registered in dependency injection.</summary>
    NoSenderConfigured = 7
}
