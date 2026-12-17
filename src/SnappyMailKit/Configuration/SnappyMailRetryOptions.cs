namespace SnappyMailKit.Configuration;

/// <summary>
/// Configures exponential backoff retry behavior for transient transport failures and timeouts.
/// </summary>
public sealed class SnappyMailRetryOptions
{
    /// <summary>
    /// Gets or sets the maximum number of retry attempts per provider after the initial attempt fails.
    /// Set to <c>0</c> to disable retries. Defaults to <c>2</c>.
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// Gets or sets the base delay for the first retry. Defaults to 250 milliseconds.
    /// </summary>
    public TimeSpan BaseDelay { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Gets or sets the upper cap on computed backoff delays. Defaults to 5 seconds.
    /// </summary>
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets or sets a value indicating whether equal jitter is applied to spread retry spikes. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseJitter { get; set; } = true;
}
