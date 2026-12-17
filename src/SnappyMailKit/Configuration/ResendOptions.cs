namespace SnappyMailKit.Configuration;

/// <summary>
/// Configuration options for the zero-SDK Resend HTTP email sender.
/// </summary>
public sealed class ResendOptions
{
    /// <summary>
    /// Gets or sets the Resend API key (starts with <c>re_</c>).
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Resend API base URI. Defaults to <c>https://api.resend.com/</c>.
    /// </summary>
    public Uri BaseUrl { get; set; } = new("https://api.resend.com/");

    /// <summary>
    /// Gets or sets the provider display name reported in receipts and metrics. Defaults to <c>Resend</c>.
    /// </summary>
    public string ProviderName { get; set; } = "Resend";
}
