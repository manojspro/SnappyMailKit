using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Configuration;
using SnappyMailKit.Models;

namespace SnappyMailKit.Senders;

/// <summary>
/// Zero-SDK, Native AOT-compatible HTTP sender for the Postmark Email API (<c>POST /email</c>).
/// </summary>
public sealed class PostmarkMailSender : ISnappyMailSender
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<PostmarkOptions> _optionsAccessor;

    /// <summary>
    /// Initializes a new instance of <see cref="PostmarkMailSender"/>.
    /// </summary>
    /// <param name="httpClientFactory">HTTP client factory.</param>
    /// <param name="optionsAccessor">Postmark provider options.</param>
    public PostmarkMailSender(
        IHttpClientFactory httpClientFactory,
        IOptions<PostmarkOptions> optionsAccessor)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        ArgumentNullException.ThrowIfNull(optionsAccessor);

        _httpClientFactory = httpClientFactory;
        _optionsAccessor = optionsAccessor;
    }

    /// <inheritdoc />
    public string ProviderName => _optionsAccessor.Value.ProviderName;

    /// <inheritdoc />
    public async ValueTask<SnappyMailSendAttemptResult> SendOnceAsync(
        SnappyMailMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        PostmarkOptions options = _optionsAccessor.Value;
        if (string.IsNullOrWhiteSpace(options.ServerToken))
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.ProviderMisconfigured, "Postmark ServerToken is missing.", "POSTMARK_NO_TOKEN"));
        }

        Uri endpoint = new(options.BaseUrl, "email");
        PostmarkSendRequest payload = BuildPayload(message, options);

        using HttpClient client = _httpClientFactory.CreateClient(SnappyMailHttpClients.Postmark);
        using HttpRequestMessage request = new(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload, SnappyMailJsonContext.Default.PostmarkSendRequest)
        };
        request.Headers.Add("X-Postmark-Server-Token", options.ServerToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            PostmarkSendResponse? body = await TryDeserializeAsync(response.Content, cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode && (body is null || body.ErrorCode == 0))
            {
                return SnappyMailSendAttemptResult.Succeeded(options.ProviderName, body?.MessageId);
            }

            SnappyMailErrorKind kind = ClassifyStatusCode(response.StatusCode);
            string errorMessage = !string.IsNullOrWhiteSpace(body?.Message)
                ? body.Message
                : $"Postmark API returned HTTP {(int)response.StatusCode} ({response.StatusCode}).";
            string? errorCode = body is not null && body.ErrorCode != 0
                ? body.ErrorCode.ToString(CultureInfo.InvariantCulture)
                : null;

            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(kind, errorMessage, errorCode, response.StatusCode));
        }
        catch (HttpRequestException ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(
                    SnappyMailErrorKind.TransientFailure,
                    $"Network error calling Postmark API: {ex.Message}",
                    "HTTP_NETWORK_ERROR",
                    ex.StatusCode,
                    ex));
        }
    }

    internal static PostmarkSendRequest BuildPayload(SnappyMailMessage message, PostmarkOptions options)
    {
        List<PostmarkHeader>? headers = null;
        if (message.Headers.Count > 0 || message.Priority != SnappyMailPriority.Normal)
        {
            headers = new List<PostmarkHeader>(message.Headers.Count + 1);
            foreach (KeyValuePair<string, string> kvp in message.Headers)
            {
                headers.Add(new PostmarkHeader { Name = kvp.Key, Value = kvp.Value });
            }

            if (message.Priority != SnappyMailPriority.Normal && !message.Headers.ContainsKey("X-Priority"))
            {
                headers.Add(new PostmarkHeader
                {
                    Name = "X-Priority",
                    Value = message.Priority == SnappyMailPriority.High ? "1" : "5"
                });
            }
        }

        List<PostmarkAttachment>? attachments = null;
        if (message.Attachments.Count > 0)
        {
            attachments = new List<PostmarkAttachment>(message.Attachments.Count);
            foreach (SnappyMailAttachment att in message.Attachments)
            {
                attachments.Add(new PostmarkAttachment
                {
                    Name = att.FileName,
                    ContentBase64 = Convert.ToBase64String(att.Content.Span),
                    ContentType = att.ContentType,
                    ContentId = att.IsInline ? $"cid:{att.ContentId}" : null
                });
            }
        }

        return new PostmarkSendRequest
        {
            From = message.From!.ToFormattedString(),
            To = string.Join(", ", message.To.Select(static a => a.ToFormattedString())),
            Cc = message.Cc.Count > 0 ? string.Join(", ", message.Cc.Select(static a => a.ToFormattedString())) : null,
            Bcc = message.Bcc.Count > 0 ? string.Join(", ", message.Bcc.Select(static a => a.ToFormattedString())) : null,
            ReplyTo = message.ReplyTo.Count > 0 ? string.Join(", ", message.ReplyTo.Select(static a => a.ToFormattedString())) : null,
            Subject = message.Subject,
            HtmlBody = message.HtmlBody,
            TextBody = message.TextBody,
            Tag = message.Tags.Count > 0 ? message.Tags[0] : null,
            MessageStream = options.MessageStream,
            Headers = headers,
            Attachments = attachments
        };
    }

    private static SnappyMailErrorKind ClassifyStatusCode(HttpStatusCode statusCode)
    {
        int code = (int)statusCode;
        if (statusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return SnappyMailErrorKind.ProviderMisconfigured;
        }

        if (statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || code >= 500)
        {
            return SnappyMailErrorKind.TransientFailure;
        }

        return SnappyMailErrorKind.PermanentFailure;
    }

    private static async ValueTask<PostmarkSendResponse?> TryDeserializeAsync(
        HttpContent content,
        CancellationToken cancellationToken)
    {
        try
        {
            return await content.ReadFromJsonAsync(
                SnappyMailJsonContext.Default.PostmarkSendResponse,
                cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
