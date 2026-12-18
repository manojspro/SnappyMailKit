using SnappyMailKit.Configuration;
using SnappyMailKit.Models;

namespace SnappyMailKit.Pipeline;

internal static class MessageValidator
{
    internal static SnappyMailError? Validate(SnappyMailMessage message, SnappyMailOptions options)
    {
        if (message.From is null)
        {
            return ValidationError("MISSING_FROM", "A sender address is required. Specify .From(...) or configure SnappyMailOptions.DefaultFrom.");
        }

        if (!SnappyMailAddress.IsValidFormat(message.From.Address))
        {
            return ValidationError("INVALID_FROM", $"Sender address '{message.From.Address}' is not a valid email address.");
        }

        int recipientCount = message.To.Count + message.Cc.Count + message.Bcc.Count;
        if (recipientCount == 0)
        {
            return ValidationError("MISSING_RECIPIENTS", "At least one recipient (To, Cc, or Bcc) is required.");
        }

        foreach (SnappyMailAddress recipient in message.AllRecipients())
        {
            if (!SnappyMailAddress.IsValidFormat(recipient.Address))
            {
                return ValidationError("INVALID_RECIPIENT", $"Recipient address '{recipient.Address}' is not a valid email address.");
            }
        }

        foreach (SnappyMailAddress replyTo in message.ReplyTo)
        {
            if (!SnappyMailAddress.IsValidFormat(replyTo.Address))
            {
                return ValidationError("INVALID_REPLY_TO", $"Reply-To address '{replyTo.Address}' is not a valid email address.");
            }
        }

        if (string.IsNullOrWhiteSpace(message.Subject))
        {
            return ValidationError("MISSING_SUBJECT", "Email subject cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(message.HtmlBody) && string.IsNullOrWhiteSpace(message.TextBody))
        {
            return ValidationError("MISSING_BODY", "Email must contain an HTML body, a plain-text body, or both.");
        }

        if (message.TimeoutOverride is { } timeout && timeout <= TimeSpan.Zero)
        {
            return ValidationError("INVALID_TIMEOUT", "Per-message timeout override must be greater than TimeSpan.Zero.");
        }

        foreach (string headerName in message.Headers.Keys)
        {
            if (!IsValidHeaderName(headerName))
            {
                return ValidationError("INVALID_HEADER_NAME", $"Header name '{headerName}' contains invalid characters.");
            }
        }

        long totalAttachmentBytes = 0;
        foreach (SnappyMailAttachment attachment in message.Attachments)
        {
            totalAttachmentBytes += attachment.SizeBytes;
        }

        if (totalAttachmentBytes > options.MaxAttachmentBytes)
        {
            return ValidationError(
                "ATTACHMENT_LIMIT_EXCEEDED",
                $"Total attachment size ({totalAttachmentBytes} bytes) exceeds MaxAttachmentBytes ({options.MaxAttachmentBytes} bytes).");
        }

        return null;
    }

    private static bool IsValidHeaderName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        foreach (char c in name)
        {
            // RFC 5322 field-name characters: printable US-ASCII 33..126 excluding ':'
            if (c < 33 || c > 126 || c == ':')
            {
                return false;
            }
        }

        return true;
    }

    private static SnappyMailError ValidationError(string code, string message)
    {
        return new SnappyMailError(SnappyMailErrorKind.Validation, message, code);
    }
}
