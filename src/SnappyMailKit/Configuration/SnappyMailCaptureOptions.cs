namespace SnappyMailKit.Configuration;

/// <summary>
/// Configuration options for the built-in in-memory email capture store.
/// </summary>
public sealed class SnappyMailCaptureOptions
{
    /// <summary>
    /// Gets or sets the maximum number of captured messages kept in memory before evicting oldest entries.
    /// Defaults to <c>1000</c>.
    /// </summary>
    public int MaxCapturedMessages { get; set; } = 1_000;

    /// <summary>
    /// Gets or sets the provider display name reported in receipts and metrics. Defaults to <c>InMemoryCapture</c>.
    /// </summary>
    public string ProviderName { get; set; } = "InMemoryCapture";
}
