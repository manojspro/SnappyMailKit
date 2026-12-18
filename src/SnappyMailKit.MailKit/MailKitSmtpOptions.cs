namespace SnappyMailKit.MailKit;

/// <summary>
/// Configuration options for the MailKit 5.1+ SMTP transport adapter.
/// </summary>
public sealed class MailKitSmtpOptions
{
    /// <summary>
    /// Gets or sets the SMTP server hostname (for example, <c>smtp.gmail.com</c> or <c>localhost</c>).
    /// </summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SMTP server port. Defaults to <c>587</c>.
    /// </summary>
    public int Port { get; set; } = 587;

    /// <summary>
    /// Gets or sets the TLS/SSL socket security mode. Defaults to <see cref="MailKitSmtpSecurity.StartTlsWhenAvailable"/>.
    /// </summary>
    public MailKitSmtpSecurity Security { get; set; } = MailKitSmtpSecurity.StartTlsWhenAvailable;

    /// <summary>
    /// Gets or sets the optional SMTP authentication username.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the optional SMTP authentication password (ignored when <see cref="OAuth2AccessTokenFactory"/> is provided).
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Gets or sets an optional asynchronous OAuth2/XOAUTH2 access token factory for Microsoft 365 / Gmail SMTP authentication.
    /// </summary>
    public Func<CancellationToken, ValueTask<string>>? OAuth2AccessTokenFactory { get; set; }

    /// <summary>
    /// Gets or sets an optional socket-level timeout for MailKit operations. Defaults to 15 seconds.
    /// </summary>
    public TimeSpan SocketTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Gets or sets a value indicating whether TLS certificate revocation checks are enabled. Defaults to <see langword="true"/>.
    /// </summary>
    public bool CheckCertificateRevocation { get; set; } = true;

    /// <summary>
    /// Gets or sets an optional EHLO/HELO local domain name.
    /// </summary>
    public string? LocalDomain { get; set; }

    /// <summary>
    /// Gets or sets the provider display name reported in receipts and metrics. Defaults to <c>MailKitSmtp</c>.
    /// </summary>
    public string ProviderName { get; set; } = "MailKitSmtp";
}
