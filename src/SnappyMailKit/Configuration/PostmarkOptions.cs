namespace SnappyMailKit.Configuration;

/// <summary>
/// Configuration options for the zero-SDK Postmark HTTP email sender.
/// </summary>
public sealed class PostmarkOptions
{
    /// <summary>
    /// Gets or sets the Postmark Server API token sent in the <c>X-Postmark-Server-Token</c> header.
    /// </summary>
    public string ServerToken { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Postmark message stream identifier. Defaults to <c>outbound</c>.
    /// </summary>
    public string MessageStream { get; set; } = "outbound";

    /// <summary>
    /// Gets or sets the Postmark API base URI. Defaults to <c>https://api.postmarkapp.com/</c>.
    /// </summary>
    public Uri BaseUrl { get; set; } = new("https://api.postmarkapp.com/");

    /// <summary>
    /// Gets or sets the provider display name reported in receipts and metrics. Defaults to <c>Postmark</c>.
    /// </summary>
    public string ProviderName { get; set; } = "Postmark";
}
