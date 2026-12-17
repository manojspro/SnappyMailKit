using System.Diagnostics.CodeAnalysis;
using SnappyMailKit.Models;

namespace SnappyMailKit.Abstractions;

/// <summary>
/// An immutable, thread-safe fluent email builder. Every configuration call returns a new draft snapshot.
/// </summary>
public interface ISnappyMailDraft
{
    /// <summary>Sets the sender address.</summary>
    /// <param name="emailAddress">The sender email address.</param>
    /// <param name="displayName">An optional display name.</param>
    /// <returns>A new draft with the sender configured.</returns>
    ISnappyMailDraft From(string emailAddress, string? displayName = null);

    /// <summary>Sets the sender address.</summary>
    /// <param name="address">The sender address object.</param>
    /// <returns>A new draft with the sender configured.</returns>
    ISnappyMailDraft From(SnappyMailAddress address);

    /// <summary>Adds a primary recipient.</summary>
    /// <param name="emailAddress">The recipient email address.</param>
    /// <param name="displayName">An optional display name.</param>
    /// <returns>A new draft with the recipient appended.</returns>
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Fluent email API intentionally uses 'To' for primary recipients.")]
    ISnappyMailDraft To(string emailAddress, string? displayName = null);

    /// <summary>Adds one or more primary recipients.</summary>
    /// <param name="addresses">Recipient addresses to append.</param>
    /// <returns>A new draft with the recipients appended.</returns>
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Fluent email API intentionally uses 'To' for primary recipients.")]
    ISnappyMailDraft To(params SnappyMailAddress[] addresses);

    /// <summary>Adds a carbon-copy (CC) recipient.</summary>
    /// <param name="emailAddress">The CC email address.</param>
    /// <param name="displayName">An optional display name.</param>
    /// <returns>A new draft with the CC recipient appended.</returns>
    ISnappyMailDraft Cc(string emailAddress, string? displayName = null);

    /// <summary>Adds a blind carbon-copy (BCC) recipient.</summary>
    /// <param name="emailAddress">The BCC email address.</param>
    /// <param name="displayName">An optional display name.</param>
    /// <returns>A new draft with the BCC recipient appended.</returns>
    ISnappyMailDraft Bcc(string emailAddress, string? displayName = null);

    /// <summary>Adds a Reply-To address.</summary>
    /// <param name="emailAddress">The Reply-To email address.</param>
    /// <param name="displayName">An optional display name.</param>
    /// <returns>A new draft with the Reply-To address appended.</returns>
    ISnappyMailDraft ReplyTo(string emailAddress, string? displayName = null);

    /// <summary>Sets the email subject line.</summary>
    /// <param name="subject">The subject line.</param>
    /// <returns>A new draft with the subject set.</returns>
    ISnappyMailDraft Subject(string subject);

    /// <summary>Sets the HTML body.</summary>
    /// <param name="htmlBody">The HTML body content.</param>
    /// <returns>A new draft with the HTML body set.</returns>
    ISnappyMailDraft Html(string htmlBody);

    /// <summary>Sets the plain-text body.</summary>
    /// <param name="textBody">The plain-text body content.</param>
    /// <returns>A new draft with the plain-text body set.</returns>
    ISnappyMailDraft Text(string textBody);

    /// <summary>Renders an HTML template using the registered <see cref="ISnappyMailTemplateRenderer"/> with automatic HTML encoding.</summary>
    /// <param name="templateText">The template containing placeholders such as <c>{{Name}}</c>.</param>
    /// <param name="values">Key-value token replacements.</param>
    /// <returns>A new draft with the rendered HTML body set.</returns>
    ISnappyMailDraft HtmlTemplate(string templateText, IReadOnlyDictionary<string, string?> values);

    /// <summary>Renders a plain-text template using the registered <see cref="ISnappyMailTemplateRenderer"/>.</summary>
    /// <param name="templateText">The template containing placeholders such as <c>{{Name}}</c>.</param>
    /// <param name="values">Key-value token replacements.</param>
    /// <returns>A new draft with the rendered plain-text body set.</returns>
    ISnappyMailDraft TextTemplate(string templateText, IReadOnlyDictionary<string, string?> values);

    /// <summary>Sets the delivery priority.</summary>
    /// <param name="priority">The priority level.</param>
    /// <returns>A new draft with the priority set.</returns>
    ISnappyMailDraft Priority(SnappyMailPriority priority);

    /// <summary>Adds or replaces a custom email header.</summary>
    /// <param name="name">The header name (for example, <c>X-Tenant-Id</c>).</param>
    /// <param name="value">The header value.</param>
    /// <returns>A new draft with the header set.</returns>
    ISnappyMailDraft Header(string name, string value);

    /// <summary>Adds a categorization tag.</summary>
    /// <param name="tag">The tag label (for example, <c>onboarding</c>).</param>
    /// <returns>A new draft with the tag appended.</returns>
    ISnappyMailDraft Tag(string tag);

    /// <summary>Attaches a pre-built <see cref="SnappyMailAttachment"/>.</summary>
    /// <param name="attachment">The attachment to add.</param>
    /// <returns>A new draft with the attachment appended.</returns>
    ISnappyMailDraft Attach(SnappyMailAttachment attachment);

    /// <summary>Attaches raw bytes as a regular file attachment.</summary>
    /// <param name="fileName">The filename shown to recipients.</param>
    /// <param name="content">The raw bytes of the attachment.</param>
    /// <param name="contentType">The MIME content type.</param>
    /// <returns>A new draft with the attachment appended.</returns>
    ISnappyMailDraft Attach(string fileName, ReadOnlyMemory<byte> content, string contentType = "application/octet-stream");

    /// <summary>Attaches an inline (CID) image or asset referenced in HTML via <c>src="cid:..."</c>.</summary>
    /// <param name="fileName">The filename.</param>
    /// <param name="content">The raw bytes of the asset.</param>
    /// <param name="contentType">The MIME content type (for example, <c>image/png</c>).</param>
    /// <param name="contentId">The Content-ID referenced in HTML.</param>
    /// <returns>A new draft with the inline attachment appended.</returns>
    ISnappyMailDraft AttachInline(string fileName, ReadOnlyMemory<byte> content, string contentType, string contentId);

    /// <summary>Sets a per-send timeout overriding the global <c>SnappyMailOptions.Timeout</c>.</summary>
    /// <param name="timeout">The timeout per transport attempt.</param>
    /// <returns>A new draft with the timeout override applied.</returns>
    ISnappyMailDraft WithTimeout(TimeSpan timeout);

    /// <summary>Materializes an immutable <see cref="SnappyMailMessage"/> snapshot without sending it.</summary>
    /// <returns>The constructed <see cref="SnappyMailMessage"/>.</returns>
    SnappyMailMessage Build();

    /// <summary>Validates, applies AI-era safety guardrails, and sends the email without throwing on delivery failure.</summary>
    /// <param name="cancellationToken">Cancellation token for the send operation.</param>
    /// <returns>A strongly typed <see cref="SnappyMailResult"/> receipt.</returns>
    ValueTask<SnappyMailResult> SendAsync(CancellationToken cancellationToken = default);

    /// <summary>Sends the email and throws <see cref="SnappyMailSendException"/> if delivery does not succeed.</summary>
    /// <param name="cancellationToken">Cancellation token for the send operation.</param>
    /// <returns>The successful <see cref="SnappyMailResult"/> receipt.</returns>
    /// <exception cref="SnappyMailSendException">Thrown when delivery fails or is blocked.</exception>
    ValueTask<SnappyMailResult> SendOrThrowAsync(CancellationToken cancellationToken = default);
}
