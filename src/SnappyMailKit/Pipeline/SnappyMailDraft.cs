using SnappyMailKit.Abstractions;
using SnappyMailKit.Models;

namespace SnappyMailKit.Pipeline;

internal sealed class SnappyMailDraft : ISnappyMailDraft
{
    private readonly SnappyMailDispatcher _dispatcher;
    private readonly ISnappyMailTemplateRenderer _templateRenderer;
    private readonly SnappyMailAddress? _from;
    private readonly IReadOnlyList<SnappyMailAddress> _to;
    private readonly IReadOnlyList<SnappyMailAddress> _cc;
    private readonly IReadOnlyList<SnappyMailAddress> _bcc;
    private readonly IReadOnlyList<SnappyMailAddress> _replyTo;
    private readonly string _subject;
    private readonly string? _htmlBody;
    private readonly string? _textBody;
    private readonly SnappyMailPriority _priority;
    private readonly IReadOnlyDictionary<string, string> _headers;
    private readonly IReadOnlyList<string> _tags;
    private readonly IReadOnlyList<SnappyMailAttachment> _attachments;
    private readonly TimeSpan? _timeoutOverride;

    internal SnappyMailDraft(
        SnappyMailDispatcher dispatcher,
        ISnappyMailTemplateRenderer templateRenderer)
        : this(
            dispatcher,
            templateRenderer,
            from: null,
            to: [],
            cc: [],
            bcc: [],
            replyTo: [],
            subject: string.Empty,
            htmlBody: null,
            textBody: null,
            priority: SnappyMailPriority.Normal,
            headers: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            tags: [],
            attachments: [],
            timeoutOverride: null)
    {
    }

    private SnappyMailDraft(
        SnappyMailDispatcher dispatcher,
        ISnappyMailTemplateRenderer templateRenderer,
        SnappyMailAddress? from,
        IReadOnlyList<SnappyMailAddress> to,
        IReadOnlyList<SnappyMailAddress> cc,
        IReadOnlyList<SnappyMailAddress> bcc,
        IReadOnlyList<SnappyMailAddress> replyTo,
        string subject,
        string? htmlBody,
        string? textBody,
        SnappyMailPriority priority,
        IReadOnlyDictionary<string, string> headers,
        IReadOnlyList<string> tags,
        IReadOnlyList<SnappyMailAttachment> attachments,
        TimeSpan? timeoutOverride)
    {
        _dispatcher = dispatcher;
        _templateRenderer = templateRenderer;
        _from = from;
        _to = to;
        _cc = cc;
        _bcc = bcc;
        _replyTo = replyTo;
        _subject = subject;
        _htmlBody = htmlBody;
        _textBody = textBody;
        _priority = priority;
        _headers = headers;
        _tags = tags;
        _attachments = attachments;
        _timeoutOverride = timeoutOverride;
    }

    public ISnappyMailDraft From(string emailAddress, string? displayName = null)
    {
        return From(new SnappyMailAddress(emailAddress, displayName));
    }

    public ISnappyMailDraft From(SnappyMailAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return CloneWith(from: address);
    }

    public ISnappyMailDraft To(string emailAddress, string? displayName = null)
    {
        return To(new SnappyMailAddress(emailAddress, displayName));
    }

    public ISnappyMailDraft To(params SnappyMailAddress[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        if (addresses.Length == 0)
        {
            return this;
        }

        List<SnappyMailAddress> next = [.. _to, .. addresses];
        return CloneWith(to: next);
    }

    public ISnappyMailDraft Cc(string emailAddress, string? displayName = null)
    {
        List<SnappyMailAddress> next = [.. _cc, new SnappyMailAddress(emailAddress, displayName)];
        return CloneWith(cc: next);
    }

    public ISnappyMailDraft Bcc(string emailAddress, string? displayName = null)
    {
        List<SnappyMailAddress> next = [.. _bcc, new SnappyMailAddress(emailAddress, displayName)];
        return CloneWith(bcc: next);
    }

    public ISnappyMailDraft ReplyTo(string emailAddress, string? displayName = null)
    {
        List<SnappyMailAddress> next = [.. _replyTo, new SnappyMailAddress(emailAddress, displayName)];
        return CloneWith(replyTo: next);
    }

    public ISnappyMailDraft Subject(string subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        return CloneWith(subject: subject);
    }

    public ISnappyMailDraft Html(string htmlBody)
    {
        ArgumentNullException.ThrowIfNull(htmlBody);
        return CloneWith(htmlBody: htmlBody);
    }

    public ISnappyMailDraft Text(string textBody)
    {
        ArgumentNullException.ThrowIfNull(textBody);
        return CloneWith(textBody: textBody);
    }

    public ISnappyMailDraft HtmlTemplate(string templateText, IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(templateText);
        ArgumentNullException.ThrowIfNull(values);
        string rendered = _templateRenderer.Render(templateText, values, htmlEncode: true);
        return CloneWith(htmlBody: rendered);
    }

    public ISnappyMailDraft TextTemplate(string templateText, IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(templateText);
        ArgumentNullException.ThrowIfNull(values);
        string rendered = _templateRenderer.Render(templateText, values, htmlEncode: false);
        return CloneWith(textBody: rendered);
    }

    public ISnappyMailDraft Priority(SnappyMailPriority priority)
    {
        return CloneWith(priority: priority);
    }

    public ISnappyMailDraft Header(string name, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);

        Dictionary<string, string> next = new(_headers, StringComparer.OrdinalIgnoreCase)
        {
            [name] = value
        };
        return CloneWith(headers: next);
    }

    public ISnappyMailDraft Tag(string tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        List<string> next = [.. _tags, tag.Trim()];
        return CloneWith(tags: next);
    }

    public ISnappyMailDraft Attach(SnappyMailAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        List<SnappyMailAttachment> next = [.. _attachments, attachment];
        return CloneWith(attachments: next);
    }

    public ISnappyMailDraft Attach(
        string fileName,
        ReadOnlyMemory<byte> content,
        string contentType = "application/octet-stream")
    {
        return Attach(new SnappyMailAttachment(fileName, content, contentType));
    }

    public ISnappyMailDraft AttachInline(
        string fileName,
        ReadOnlyMemory<byte> content,
        string contentType,
        string contentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentId);
        return Attach(new SnappyMailAttachment(fileName, content, contentType, contentId));
    }

    public ISnappyMailDraft WithTimeout(TimeSpan timeout)
    {
        return CloneWith(timeoutOverride: timeout);
    }

    public SnappyMailMessage Build()
    {
        return new SnappyMailMessage(
            from: _from,
            to: _to,
            cc: _cc,
            bcc: _bcc,
            replyTo: _replyTo,
            subject: _subject,
            htmlBody: _htmlBody,
            textBody: _textBody,
            priority: _priority,
            headers: _headers,
            tags: _tags,
            attachments: _attachments,
            timeoutOverride: _timeoutOverride);
    }

    public ValueTask<SnappyMailResult> SendAsync(CancellationToken cancellationToken = default)
    {
        return _dispatcher.DispatchAsync(Build(), cancellationToken);
    }

    public async ValueTask<SnappyMailResult> SendOrThrowAsync(CancellationToken cancellationToken = default)
    {
        SnappyMailResult result = await SendAsync(cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            throw new SnappyMailSendException(result);
        }

        return result;
    }

    private SnappyMailDraft CloneWith(
        SnappyMailAddress? from = null,
        IReadOnlyList<SnappyMailAddress>? to = null,
        IReadOnlyList<SnappyMailAddress>? cc = null,
        IReadOnlyList<SnappyMailAddress>? bcc = null,
        IReadOnlyList<SnappyMailAddress>? replyTo = null,
        string? subject = null,
        string? htmlBody = null,
        string? textBody = null,
        SnappyMailPriority? priority = null,
        IReadOnlyDictionary<string, string>? headers = null,
        IReadOnlyList<string>? tags = null,
        IReadOnlyList<SnappyMailAttachment>? attachments = null,
        TimeSpan? timeoutOverride = null)
    {
        return new SnappyMailDraft(
            _dispatcher,
            _templateRenderer,
            from ?? _from,
            to ?? _to,
            cc ?? _cc,
            bcc ?? _bcc,
            replyTo ?? _replyTo,
            subject ?? _subject,
            htmlBody ?? _htmlBody,
            textBody ?? _textBody,
            priority ?? _priority,
            headers ?? _headers,
            tags ?? _tags,
            attachments ?? _attachments,
            timeoutOverride ?? _timeoutOverride);
    }
}
