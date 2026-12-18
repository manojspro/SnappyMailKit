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
/// Zero-SDK, Native AOT-compatible HTTP sender for the Resend Email API (<c>POST /emails</c>).
/// </summary>
public sealed class ResendMailSender : ISnappyMailSender
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<ResendOptions> _optionsAccessor;

    /// <summary>
    /// Initializes a new instance of <see cref="ResendMailSender"/>.
    /// </summary>
    /// <param name="httpClientFactory">HTTP client factory.</param>
    /// <param name="optionsAccessor">Resend provider options.</param>
    public ResendMailSender(
        IHttpClientFactory httpClientFactory,
        IOptions<ResendOptions> optionsAccessor)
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

        ResendOptions options = _optionsAccessor.Value;
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.ProviderMisconfigured, "Resend ApiKey is missing.", "RESEND_NO_API_KEY"));
        }

        Uri endpoint = new(options.BaseUrl, "emails");
        ResendSendRequest payload = BuildPayload(message);

        using HttpClient client = _httpClientFactory.CreateClient(SnappyMailHttpClients.Resend);
        using HttpRequestMessage request = new(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload, SnappyMailJsonContext.Default.ResendSendRequest)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                ResendSendResponse? body = await TryDeserializeAsync(
                    response.Content,
                    SnappyMailJsonContext.Default.ResendSendResponse,
                    cancellationToken).ConfigureAwait(false);

                return SnappyMailSendAttemptResult.Succeeded(options.ProviderName, body?.Id);
            }

            ResendErrorResponse? errorBody = await TryDeserializeAsync(
                response.Content,
                SnappyMailJsonContext.Default.ResendErrorResponse,
                cancellationToken).ConfigureAwait(false);

            SnappyMailErrorKind kind = ClassifyStatusCode(response.StatusCode);
            string errorMessage = !string.IsNullOrWhiteSpace(errorBody?.Message)
                ? errorBody.Message
                : $"Resend API returned HTTP {(int)response.StatusCode} ({response.StatusCode}).";

            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(kind, errorMessage, errorBody?.Name, response.StatusCode));
        }
        catch (HttpRequestException ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(
                    SnappyMailErrorKind.TransientFailure,
                    $"Network error calling Resend API: {ex.Message}",
                    "HTTP_NETWORK_ERROR",
                    ex.StatusCode,
                    ex));
        }
    }

    internal static ResendSendRequest BuildPayload(SnappyMailMessage message)
    {
        Dictionary<string, string>? headers = message.Headers.Count > 0
            ? new Dictionary<string, string>(message.Headers, StringComparer.OrdinalIgnoreCase)
            : null;

        if (message.Priority != SnappyMailPriority.Normal)
        {
            headers ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            headers["X-Priority"] = message.Priority == SnappyMailPriority.High ? "1" : "5";
        }

        List<ResendTag>? tags = null;
        if (message.Tags.Count > 0)
        {
            tags = new List<ResendTag>(message.Tags.Count);
            for (int i = 0; i < message.Tags.Count; i++)
            {
                string key = i == 0 ? "category" : $"tag_{i.ToString(CultureInfo.InvariantCulture)}";
                tags.Add(new ResendTag { Name = key, Value = message.Tags[i] });
            }
        }

        List<ResendAttachment>? attachments = null;
        if (message.Attachments.Count > 0)
        {
            attachments = new List<ResendAttachment>(message.Attachments.Count);
            foreach (SnappyMailAttachment att in message.Attachments)
            {
                attachments.Add(new ResendAttachment
                {
                    FileName = att.FileName,
                    ContentBase64 = Convert.ToBase64String(att.Content.Span),
                    ContentType = att.ContentType,
                    ContentId = att.ContentId
                });
            }
        }

        return new ResendSendRequest
        {
            From = message.From!.ToFormattedString(),
            To = [.. message.To.Select(static a => a.ToFormattedString())],
            Cc = message.Cc.Count > 0 ? [.. message.Cc.Select(static a => a.ToFormattedString())] : null,
            Bcc = message.Bcc.Count > 0 ? [.. message.Bcc.Select(static a => a.ToFormattedString())] : null,
            ReplyTo = message.ReplyTo.Count > 0 ? [.. message.ReplyTo.Select(static a => a.ToFormattedString())] : null,
            Subject = message.Subject,
            Html = message.HtmlBody,
            Text = message.TextBody,
            Headers = headers,
            Tags = tags,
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

    private static async ValueTask<T?> TryDeserializeAsync<T>(
        HttpContent content,
        System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken)
    {
        try
        {
            return await content.ReadFromJsonAsync(typeInfo, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return default;
        }
        catch (NotSupportedException)
        {
            return default;
        }
    }
}
