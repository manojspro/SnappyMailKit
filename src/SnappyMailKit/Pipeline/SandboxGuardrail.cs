using SnappyMailKit.Configuration;
using SnappyMailKit.Models;

namespace SnappyMailKit.Pipeline;

internal readonly record struct SandboxDecision(
    bool IsBlocked,
    bool WasRedirected,
    SnappyMailMessage Message,
    int OriginalRecipientCount,
    string? BlockReason);

internal static class SandboxGuardrail
{
    internal static SandboxDecision Evaluate(SnappyMailMessage message, SnappyMailSandboxOptions sandbox)
    {
        if (!sandbox.IsEnabled)
        {
            return new SandboxDecision(false, false, message, 0, null);
        }

        List<SnappyMailAddress> allRecipients = [.. message.AllRecipients()];
        bool hasAllowlist = sandbox.AllowedRecipientDomains.Count > 0;

        if (hasAllowlist)
        {
            List<string> unauthorized = [];
            foreach (SnappyMailAddress recipient in allRecipients)
            {
                if (!IsDomainAllowed(recipient.Domain, sandbox.AllowedRecipientDomains))
                {
                    unauthorized.Add(recipient.Address);
                }
            }

            if (unauthorized.Count == 0)
            {
                return new SandboxDecision(false, false, message, 0, null);
            }

            if (sandbox.RedirectAllTo is null)
            {
                string blockedList = string.Join(", ", unauthorized);
                return new SandboxDecision(
                    IsBlocked: true,
                    WasRedirected: false,
                    Message: message,
                    OriginalRecipientCount: allRecipients.Count,
                    BlockReason: $"Recipient(s) outside AllowedRecipientDomains: {blockedList}");
            }

            SnappyMailMessage redirected = RedirectMessage(message, allRecipients, sandbox);
            return new SandboxDecision(false, true, redirected, allRecipients.Count, null);
        }

        // RedirectAllTo is set without an allowlist -> unconditionally redirect unless already solely targeting RedirectAllTo.
        if (sandbox.RedirectAllTo is not null)
        {
            SnappyMailMessage redirected = RedirectMessage(message, allRecipients, sandbox);
            return new SandboxDecision(false, true, redirected, allRecipients.Count, null);
        }

        return new SandboxDecision(false, false, message, 0, null);
    }

    internal static bool IsDomainAllowed(string domain, ISet<string> allowedDomains)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            return false;
        }

        if (allowedDomains.Contains(domain))
        {
            return true;
        }

        foreach (string pattern in allowedDomains)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                continue;
            }

            string trimmed = pattern.Trim();
            if (trimmed.StartsWith("*.", StringComparison.Ordinal) && trimmed.Length > 2)
            {
                string suffix = trimmed[1..]; // includes leading '.'
                if (domain.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && domain.Length > suffix.Length)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static SnappyMailMessage RedirectMessage(
        SnappyMailMessage original,
        List<SnappyMailAddress> allOriginalRecipients,
        SnappyMailSandboxOptions sandbox)
    {
        SnappyMailAddress target = HeaderSanitizer.SanitizeAddress(sandbox.RedirectAllTo!);

        Dictionary<string, string> headers = new(original.Headers, StringComparer.OrdinalIgnoreCase)
        {
            [HeaderSanitizer.StripControlCharacters(sandbox.OriginalRecipientsHeaderName)] =
                string.Join(", ", allOriginalRecipients.Select(static r => r.Address))
        };

        return new SnappyMailMessage(
            from: original.From,
            to: [target],
            cc: [],
            bcc: [],
            replyTo: original.ReplyTo,
            subject: original.Subject,
            htmlBody: original.HtmlBody,
            textBody: original.TextBody,
            priority: original.Priority,
            headers: headers,
            tags: original.Tags,
            attachments: original.Attachments,
            timeoutOverride: original.TimeoutOverride);
    }
}
