using SnappyMailKit.Models;

namespace SnappyMailKit.Configuration;

/// <summary>
/// Configures AI-era recipient guardrails to prevent dev boxes, staging servers, or autonomous agents from emailing real customers.
/// </summary>
public sealed class SnappyMailSandboxOptions
{
    /// <summary>
    /// Gets the set of allowed recipient domains (case-insensitive, e.g. <c>mycompany.com</c>).
    /// When non-empty, any email with a recipient outside these domains is either redirected to <see cref="RedirectAllTo"/> or blocked.
    /// </summary>
    public ISet<string> AllowedRecipientDomains { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets or sets a safe test inbox address.
    /// When set and either <see cref="AllowedRecipientDomains"/> is empty (redirect-all mode) or a recipient is outside the allowlist,
    /// all recipients are replaced with this address and the originals are preserved in <see cref="OriginalRecipientsHeaderName"/>.
    /// </summary>
    public SnappyMailAddress? RedirectAllTo { get; set; }

    /// <summary>
    /// Gets or sets the header name used to preserve original recipients when a message is redirected by the sandbox.
    /// Defaults to <c>X-SnappyMail-Original-Recipients</c>.
    /// </summary>
    public string OriginalRecipientsHeaderName { get; set; } = "X-SnappyMail-Original-Recipients";

    /// <summary>
    /// Gets a value indicating whether any sandbox guardrail is active.
    /// </summary>
    public bool IsEnabled => AllowedRecipientDomains.Count > 0 || RedirectAllTo is not null;
}
