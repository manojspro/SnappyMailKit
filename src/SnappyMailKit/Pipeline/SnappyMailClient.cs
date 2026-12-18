using SnappyMailKit.Abstractions;
using SnappyMailKit.Models;

namespace SnappyMailKit.Pipeline;

internal sealed class SnappyMailClient : ISnappyMail
{
    private readonly SnappyMailDispatcher _dispatcher;
    private readonly ISnappyMailTemplateRenderer _templateRenderer;

    public SnappyMailClient(
        SnappyMailDispatcher dispatcher,
        ISnappyMailTemplateRenderer templateRenderer)
    {
        _dispatcher = dispatcher;
        _templateRenderer = templateRenderer;
    }

    public ISnappyMailDraft Create()
    {
        return new SnappyMailDraft(_dispatcher, _templateRenderer);
    }

    public ISnappyMailDraft To(string emailAddress, string? displayName = null)
    {
        return Create().To(emailAddress, displayName);
    }

    public ISnappyMailDraft To(params SnappyMailAddress[] addresses)
    {
        return Create().To(addresses);
    }

    public ISnappyMailDraft From(string emailAddress, string? displayName = null)
    {
        return Create().From(emailAddress, displayName);
    }

    public ISnappyMailDraft Subject(string subject)
    {
        return Create().Subject(subject);
    }

    public ValueTask<SnappyMailResult> SendAsync(SnappyMailMessage message, CancellationToken cancellationToken = default)
    {
        return _dispatcher.DispatchAsync(message, cancellationToken);
    }

    public async ValueTask<SnappyMailResult> SendOrThrowAsync(SnappyMailMessage message, CancellationToken cancellationToken = default)
    {
        SnappyMailResult result = await SendAsync(message, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            throw new SnappyMailSendException(result);
        }

        return result;
    }
}
