using MimeKit;
using SnappyMailKit.Models;

namespace SnappyMailKit.MailKit;

internal static class MimeMessageMapper
{
    internal static MimeMessage ToMimeMessage(SnappyMailMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        MimeMessage mime = new()
        {
            Subject = message.Subject,
            Priority = message.Priority switch
            {
                SnappyMailPriority.High => MessagePriority.Urgent,
                SnappyMailPriority.Low => MessagePriority.NonUrgent,
                _ => MessagePriority.Normal
            }
        };

        if (message.From is not null)
        {
            mime.From.Add(ToMailboxAddress(message.From));
        }

        foreach (SnappyMailAddress addr in message.To)
        {
            mime.To.Add(ToMailboxAddress(addr));
        }

        foreach (SnappyMailAddress addr in message.Cc)
        {
            mime.Cc.Add(ToMailboxAddress(addr));
        }

        foreach (SnappyMailAddress addr in message.Bcc)
        {
            mime.Bcc.Add(ToMailboxAddress(addr));
        }

        foreach (SnappyMailAddress addr in message.ReplyTo)
        {
            mime.ReplyTo.Add(ToMailboxAddress(addr));
        }

        foreach (KeyValuePair<string, string> kvp in message.Headers)
        {
            mime.Headers.Replace(kvp.Key, kvp.Value);
        }

        if (message.Tags.Count > 0 && !mime.Headers.Contains("X-SnappyMail-Tags"))
        {
            mime.Headers.Add("X-SnappyMail-Tags", string.Join(", ", message.Tags));
        }

        BodyBuilder bodyBuilder = new()
        {
            HtmlBody = message.HtmlBody,
            TextBody = message.TextBody
        };

        foreach (SnappyMailAttachment attachment in message.Attachments)
        {
            ContentType contentType = ContentType.TryParse(attachment.ContentType, out ContentType? parsed)
                ? parsed
                : new ContentType("application", "octet-stream");

            byte[] data = attachment.Content.ToArray();

            if (attachment.IsInline)
            {
                MimeEntity resource = bodyBuilder.LinkedResources.Add(attachment.FileName, data, contentType);
                resource.ContentId = attachment.ContentId;
            }
            else
            {
                bodyBuilder.Attachments.Add(attachment.FileName, data, contentType);
            }
        }

        mime.Body = bodyBuilder.ToMessageBody();
        return mime;
    }

    private static MailboxAddress ToMailboxAddress(SnappyMailAddress address)
    {
        return new MailboxAddress(address.DisplayName ?? string.Empty, address.Address);
    }
}
