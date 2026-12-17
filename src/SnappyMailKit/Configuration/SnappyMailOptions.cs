using SnappyMailKit.Models;

namespace SnappyMailKit.Configuration;

/// <summary>
/// Global configuration options for SnappyMailKit.
/// </summary>
public sealed class SnappyMailOptions
{
    /// <summary>
    /// Gets or sets the default sender address used whenever a message does not specify its own <c>From</c>.
    /// </summary>
    public SnappyMailAddress? DefaultFrom { get; set; }

    /// <summary>
    /// Gets or sets an optional default Reply-To address applied when a message specifies none.
    /// </summary>
    public SnappyMailAddress? DefaultReplyTo { get; set; }

    /// <summary>
    /// Gets or sets the default per-attempt send timeout. Defaults to 15 seconds.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Gets or sets the maximum combined size of all attachments on a single message in bytes.
    /// Defaults to 25 MiB (<c>26_214_400</c> bytes).
    /// </summary>
    public long MaxAttachmentBytes { get; set; } = 25L * 1024L * 1024L;

    /// <summary>
    /// Gets the AI-era recipient safety sandbox configuration.
    /// </summary>
    public SnappyMailSandboxOptions Sandbox { get; } = new();

    /// <summary>
    /// Gets the transient failure retry configuration.
    /// </summary>
    public SnappyMailRetryOptions Retry { get; } = new();
}
