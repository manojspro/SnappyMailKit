using System.Text;
using SnappyMailKit.Configuration;
using SnappyMailKit.Models;

namespace SnappyMailKit.Pipeline;

internal static class HeaderSanitizer
{
    internal static string StripControlCharacters(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (!ContainsControlChar(value))
        {
            return value.Trim();
        }

        StringBuilder sb = new(value.Length);
        foreach (char c in value)
        {
            if (c is not '\r' and not '\n' and not '\0')
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Trim();
    }

    internal static SnappyMailAddress SanitizeAddress(SnappyMailAddress address)
    {
        string? cleanDisplay = string.IsNullOrWhiteSpace(address.DisplayName)
            ? null
            : StripControlCharacters(address.DisplayName);

        if (string.IsNullOrEmpty(cleanDisplay))
        {
            cleanDisplay = null;
        }

        return string.Equals(cleanDisplay, address.DisplayName, StringComparison.Ordinal)
            ? address
            : new SnappyMailAddress(address.Address, cleanDisplay);
    }

    internal static SnappyMailMessage SanitizeAndApplyDefaults(
        SnappyMailMessage message,
        SnappyMailOptions options)
    {
        SnappyMailAddress? resolvedFrom = message.From ?? options.DefaultFrom;
        if (resolvedFrom is not null)
        {
            resolvedFrom = SanitizeAddress(resolvedFrom);
        }

        List<SnappyMailAddress> to = SanitizeAddressList(message.To);
        List<SnappyMailAddress> cc = SanitizeAddressList(message.Cc);
        List<SnappyMailAddress> bcc = SanitizeAddressList(message.Bcc);

        IReadOnlyList<SnappyMailAddress> sourceReplyTo = message.ReplyTo.Count > 0
            ? message.ReplyTo
            : options.DefaultReplyTo is not null
                ? [options.DefaultReplyTo]
                : [];
        List<SnappyMailAddress> replyTo = SanitizeAddressList(sourceReplyTo);

        string cleanSubject = StripControlCharacters(message.Subject);

        Dictionary<string, string> cleanHeaders = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, string> kvp in message.Headers)
        {
            string cleanKey = StripControlCharacters(kvp.Key);
            string cleanVal = StripControlCharacters(kvp.Value);
            cleanHeaders[cleanKey] = cleanVal;
        }

        List<string> cleanTags = new(message.Tags.Count);
        foreach (string tag in message.Tags)
        {
            string cleanTag = StripControlCharacters(tag);
            if (!string.IsNullOrEmpty(cleanTag))
            {
                cleanTags.Add(cleanTag);
            }
        }

        List<SnappyMailAttachment> cleanAttachments = new(message.Attachments.Count);
        foreach (SnappyMailAttachment att in message.Attachments)
        {
            string cleanFileName = StripControlCharacters(att.FileName);
            string cleanContentType = StripControlCharacters(att.ContentType);
            string? cleanContentId = att.ContentId is null ? null : StripControlCharacters(att.ContentId);

            if (string.IsNullOrEmpty(cleanFileName))
            {
                cleanFileName = "attachment.bin";
            }

            if (string.IsNullOrEmpty(cleanContentType))
            {
                cleanContentType = "application/octet-stream";
            }

            if (string.IsNullOrEmpty(cleanContentId))
            {
                cleanContentId = null;
            }

            cleanAttachments.Add(new SnappyMailAttachment(cleanFileName, att.Content, cleanContentType, cleanContentId));
        }

        return new SnappyMailMessage(
            from: resolvedFrom,
            to: to,
            cc: cc,
            bcc: bcc,
            replyTo: replyTo,
            subject: cleanSubject,
            htmlBody: message.HtmlBody,
            textBody: message.TextBody,
            priority: message.Priority,
            headers: cleanHeaders,
            tags: cleanTags,
            attachments: cleanAttachments,
            timeoutOverride: message.TimeoutOverride);
    }

    private static List<SnappyMailAddress> SanitizeAddressList(IReadOnlyList<SnappyMailAddress> addresses)
    {
        List<SnappyMailAddress> sanitized = new(addresses.Count);
        foreach (SnappyMailAddress addr in addresses)
        {
            sanitized.Add(SanitizeAddress(addr));
        }

        return sanitized;
    }

    private static bool ContainsControlChar(string value)
    {
        foreach (char c in value)
        {
            if (c is '\r' or '\n' or '\0')
            {
                return true;
            }
        }

        return false;
    }
}
