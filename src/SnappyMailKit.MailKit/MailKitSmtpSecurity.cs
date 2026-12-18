namespace SnappyMailKit.MailKit;

/// <summary>
/// Specifies the TLS/SSL transport security mode for MailKit SMTP connections.
/// </summary>
public enum MailKitSmtpSecurity
{
    /// <summary>Automatically choose based on the port (465 uses SSL on connect; others upgrade via STARTTLS when supported).</summary>
    Auto = 0,

    /// <summary>No TLS/SSL encryption (use only for local development mail catchers such as Mailpit).</summary>
    None = 1,

    /// <summary>Implicit SSL/TLS immediately upon connection (standard for port 465).</summary>
    SslOnConnect = 2,

    /// <summary>Require STARTTLS upgrade immediately after connecting (recommended for port 587).</summary>
    StartTls = 3,

    /// <summary>Upgrade via STARTTLS when advertised by the server.</summary>
    StartTlsWhenAvailable = 4
}
