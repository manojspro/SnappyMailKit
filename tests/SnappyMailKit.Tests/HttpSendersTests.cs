using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SnappyMailKit.Configuration;
using SnappyMailKit.Models;
using SnappyMailKit.Senders;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class HttpSendersTests
{
    private static readonly byte[] AttachmentBytes = Encoding.UTF8.GetBytes("hello");

    private static SnappyMailMessage CreateRichMessage()
    {
        return new SnappyMailMessage(
            from: new SnappyMailAddress("noreply@myapp.com", "MyApp"),
            to: [new SnappyMailAddress("user@example.com", "Manoj")],
            cc: [new SnappyMailAddress("cc@example.com")],
            bcc: [new SnappyMailAddress("bcc@example.com")],
            replyTo: [new SnappyMailAddress("support@myapp.com")],
            subject: "Welcome!",
            htmlBody: "<h1>Hi</h1>",
            textBody: "Hi",
            priority: SnappyMailPriority.High,
            headers: new Dictionary<string, string> { ["X-Tenant"] = "t1" },
            tags: ["onboarding", "vip"],
            attachments:
            [
                new SnappyMailAttachment("note.txt", AttachmentBytes, "text/plain"),
                new SnappyMailAttachment("logo.png", AttachmentBytes, "image/png", "logo-1")
            ]);
    }

    [Fact]
    public async Task ResendMailSender_SerializesPayloadAndParsesSuccessResponse()
    {
        string? capturedBody = null;
        string? capturedAuth = null;
        Uri? capturedUri = null;

        using StubHttpMessageHandler handler = new(async (req, ct) =>
        {
            capturedUri = req.RequestUri;
            capturedAuth = req.Headers.Authorization?.ToString();
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return JsonResponse(HttpStatusCode.OK, """{"id":"re_msg_99"}""");
        });

        ResendMailSender sender = new(
            new StubHttpClientFactory(handler),
            Options.Create(new ResendOptions { ApiKey = "re_secret_123" }));

        SnappyMailSendAttemptResult result = await sender.SendOnceAsync(CreateRichMessage());

        Assert.True(result.IsSuccess);
        Assert.Equal("re_msg_99", result.MessageId);
        Assert.Equal("https://api.resend.com/emails", capturedUri?.ToString());
        Assert.Equal("Bearer re_secret_123", capturedAuth);

        using JsonDocument doc = JsonDocument.Parse(capturedBody!);
        JsonElement root = doc.RootElement;
        Assert.Equal("MyApp <noreply@myapp.com>", root.GetProperty("from").GetString());
        Assert.Equal("Welcome!", root.GetProperty("subject").GetString());
        Assert.Equal("1", root.GetProperty("headers").GetProperty("X-Priority").GetString());
        Assert.Equal(2, root.GetProperty("tags").GetArrayLength());
        Assert.Equal("logo-1", root.GetProperty("attachments")[1].GetProperty("content_id").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, SnappyMailErrorKind.ProviderMisconfigured)]
    [InlineData(HttpStatusCode.Forbidden, SnappyMailErrorKind.ProviderMisconfigured)]
    [InlineData(HttpStatusCode.TooManyRequests, SnappyMailErrorKind.TransientFailure)]
    [InlineData(HttpStatusCode.ServiceUnavailable, SnappyMailErrorKind.TransientFailure)]
    [InlineData(HttpStatusCode.UnprocessableEntity, SnappyMailErrorKind.PermanentFailure)]
    public async Task ResendMailSender_ClassifiesHttpErrorStatusCodes(HttpStatusCode status, SnappyMailErrorKind expectedKind)
    {
        using StubHttpMessageHandler handler = new((_, _) =>
            Task.FromResult(JsonResponse(status, """{"name":"api_error","message":"boom"}""")));

        ResendMailSender sender = new(
            new StubHttpClientFactory(handler),
            Options.Create(new ResendOptions { ApiKey = "re_test" }));

        SnappyMailSendAttemptResult result = await sender.SendOnceAsync(CreateRichMessage());

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedKind, result.Error?.Kind);
        Assert.Equal("boom", result.Error?.Message);
        Assert.Equal("api_error", result.Error?.Code);
    }

    [Fact]
    public async Task ResendMailSender_HandlesMissingApiKeyInvalidJsonAndNetworkErrors()
    {
        using StubHttpMessageHandler okBadJson = new((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, "not-json")));

        ResendMailSender noKeySender = new(new StubHttpClientFactory(okBadJson), Options.Create(new ResendOptions { ApiKey = "" }));
        Assert.Equal(SnappyMailErrorKind.ProviderMisconfigured, (await noKeySender.SendOnceAsync(CreateRichMessage())).Error?.Kind);

        ResendMailSender badJsonSender = new(new StubHttpClientFactory(okBadJson), Options.Create(new ResendOptions { ApiKey = "re_key" }));
        Assert.True((await badJsonSender.SendOnceAsync(CreateRichMessage())).IsSuccess);

        using StubHttpMessageHandler netFail = new((_, _) => throw new HttpRequestException("dns failed"));
        ResendMailSender netSender = new(new StubHttpClientFactory(netFail), Options.Create(new ResendOptions { ApiKey = "re_key" }));
        Assert.Equal(SnappyMailErrorKind.TransientFailure, (await netSender.SendOnceAsync(CreateRichMessage())).Error?.Kind);
    }

    [Fact]
    public async Task PostmarkMailSender_SerializesPayloadAndHandlesLogicalErrors()
    {
        string? capturedBody = null;
        string? capturedToken = null;
        Uri? capturedUri = null;

        using StubHttpMessageHandler handler = new(async (req, ct) =>
        {
            capturedUri = req.RequestUri;
            capturedToken = req.Headers.GetValues("X-Postmark-Server-Token").FirstOrDefault();
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return JsonResponse(HttpStatusCode.OK, """{"MessageID":"pm_guid_1","ErrorCode":0,"Message":"OK"}""");
        });

        PostmarkMailSender sender = new(
            new StubHttpClientFactory(handler),
            Options.Create(new PostmarkOptions { ServerToken = "pm_tok", MessageStream = "transactional" }));

        SnappyMailSendAttemptResult result = await sender.SendOnceAsync(CreateRichMessage());

        Assert.True(result.IsSuccess);
        Assert.Equal("pm_guid_1", result.MessageId);
        Assert.Equal("https://api.postmarkapp.com/email", capturedUri?.ToString());
        Assert.Equal("pm_tok", capturedToken);

        using JsonDocument doc = JsonDocument.Parse(capturedBody!);
        JsonElement root = doc.RootElement;
        Assert.Equal("transactional", root.GetProperty("MessageStream").GetString());
        Assert.Equal("onboarding", root.GetProperty("Tag").GetString());
        Assert.Equal("cid:logo-1", root.GetProperty("Attachments")[1].GetProperty("ContentID").GetString());

        using StubHttpMessageHandler logicalErr = new((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.UnprocessableEntity, """{"ErrorCode":406,"Message":"Inactive recipient"}""")));
        PostmarkMailSender errSender = new(new StubHttpClientFactory(logicalErr), Options.Create(new PostmarkOptions { ServerToken = "pm_tok" }));
        SnappyMailSendAttemptResult errResult = await errSender.SendOnceAsync(CreateRichMessage());

        Assert.False(errResult.IsSuccess);
        Assert.Equal(SnappyMailErrorKind.PermanentFailure, errResult.Error?.Kind);
        Assert.Equal("406", errResult.Error?.Code);

        PostmarkMailSender noToken = new(new StubHttpClientFactory(logicalErr), Options.Create(new PostmarkOptions { ServerToken = "" }));
        Assert.Equal(SnappyMailErrorKind.ProviderMisconfigured, (await noToken.SendOnceAsync(CreateRichMessage())).Error?.Kind);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string json)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            return new HttpClient(handler, disposeHandler: false);
        }
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return responder(request, cancellationToken);
        }
    }
}
