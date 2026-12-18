using System.Text;
using SnappyMailKit.Configuration;
using SnappyMailKit.MailKit;
using SnappyMailKit.Models;
using SnappyMailKit.Pipeline;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class ModelsAndValidationTests
{
    private static readonly byte[] SamplePdfBytes = [0x25, 0x50, 0x44, 0x46];

    [Theory]
    [InlineData("user@example.com", true)]
    [InlineData("first.last+tag@sub.example.co.in", true)]
    [InlineData("not-an-email", false)]
    [InlineData("user@localhost", false)]
    [InlineData("user@.example.com", false)]
    [InlineData("user@example.com.", false)]
    [InlineData("user@example.com\r\nBcc:evil@x.com", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void SnappyMailAddress_IsValidFormat_ValidatesExpectedCases(string input, bool expected)
    {
        Assert.Equal(expected, SnappyMailAddress.IsValidFormat(input));
    }

    [Fact]
    public void SnappyMailAddress_ExtractsDomainAndFormatsDisplayName()
    {
        SnappyMailAddress addr = new("  manoj@example.com ", "  Manoj  ");

        Assert.Equal("manoj@example.com", addr.Address);
        Assert.Equal("Manoj", addr.DisplayName);
        Assert.Equal("example.com", addr.Domain);
        Assert.Equal("Manoj <manoj@example.com>", addr.ToFormattedString());
        Assert.Equal("Manoj <manoj@example.com>", addr.ToString());

        SnappyMailAddress plain = new("ops@example.org", "   ");
        Assert.Null(plain.DisplayName);
        Assert.Equal("ops@example.org", plain.ToFormattedString());
    }

    [Fact]
    public async Task SnappyMailAttachment_FromFileAsync_InfersMimeTypeAndReadsBytes()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"snappymail-test-{Guid.NewGuid():N}.pdf");
        try
        {
            await File.WriteAllBytesAsync(tempPath, SamplePdfBytes);

            SnappyMailAttachment attachment = await SnappyMailAttachment.FromFileAsync(
                tempPath,
                contentId: "doc-1");

            Assert.Equal("application/pdf", attachment.ContentType);
            Assert.Equal(Path.GetFileName(tempPath), attachment.FileName);
            Assert.Equal(SamplePdfBytes, attachment.Content.ToArray());
            Assert.True(attachment.IsInline);
            Assert.Equal(4, attachment.SizeBytes);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    [Fact]
    public void HeaderSanitizer_StripsCrLfAndNullAndAppliesDefaults()
    {
        SnappyMailOptions options = new()
        {
            DefaultFrom = new SnappyMailAddress("noreply@myapp.com", "MyApp\r\nEvil"),
            DefaultReplyTo = new SnappyMailAddress("reply@myapp.com", "Support\nDesk")
        };

        SnappyMailMessage raw = new(
            from: null,
            to: [new SnappyMailAddress("user@example.com", "User\r\nBcc:evil@x.com")],
            subject: "Hello\r\nBcc: hacker@evil.com\0!",
            textBody: "Body",
            headers: new Dictionary<string, string>
            {
                ["X-Custom\r\n"] = "value\r\ninjected"
            },
            tags: ["onboarding\r\n", "\r\n"],
            attachments: [new SnappyMailAttachment("doc\r\n.txt", Encoding.UTF8.GetBytes("hi"), "text/plain\n", "cid\r\n1")]);

        SnappyMailMessage sanitized = HeaderSanitizer.SanitizeAndApplyDefaults(raw, options);

        Assert.Equal("MyAppEvil", sanitized.From?.DisplayName);
        Assert.Single(sanitized.ReplyTo);
        Assert.Equal("SupportDesk", sanitized.ReplyTo[0].DisplayName);
        Assert.Equal("UserBcc:evil@x.com", sanitized.To[0].DisplayName);
        Assert.Equal("HelloBcc: hacker@evil.com!", sanitized.Subject);
        Assert.Equal("valueinjected", sanitized.Headers["X-Custom"]);
        Assert.Single(sanitized.Tags);
        Assert.Equal("onboarding", sanitized.Tags[0]);
        Assert.Equal("doc.txt", sanitized.Attachments[0].FileName);
        Assert.Equal("text/plain", sanitized.Attachments[0].ContentType);
        Assert.Equal("cid1", sanitized.Attachments[0].ContentId);
    }

    [Fact]
    public void MessageValidator_RejectsInvalidMessagesWithSpecificCodes()
    {
        SnappyMailOptions options = new() { MaxAttachmentBytes = 3 };
        SnappyMailAddress validFrom = new("sender@example.com");
        SnappyMailAddress validTo = new("to@example.com");

        Assert.Equal("MISSING_FROM", MessageValidator.Validate(new SnappyMailMessage(null, [validTo], subject: "Hi", textBody: "Body"), options)?.Code);
        Assert.Equal("INVALID_FROM", MessageValidator.Validate(new SnappyMailMessage(new SnappyMailAddress("bad"), [validTo], subject: "Hi", textBody: "Body"), options)?.Code);
        Assert.Equal("MISSING_RECIPIENTS", MessageValidator.Validate(new SnappyMailMessage(validFrom, [], subject: "Hi", textBody: "Body"), options)?.Code);
        Assert.Equal("INVALID_RECIPIENT", MessageValidator.Validate(new SnappyMailMessage(validFrom, [new SnappyMailAddress("bad")], subject: "Hi", textBody: "Body"), options)?.Code);
        Assert.Equal("INVALID_REPLY_TO", MessageValidator.Validate(new SnappyMailMessage(validFrom, [validTo], replyTo: [new SnappyMailAddress("bad")], subject: "Hi", textBody: "Body"), options)?.Code);
        Assert.Equal("MISSING_SUBJECT", MessageValidator.Validate(new SnappyMailMessage(validFrom, [validTo], subject: "  ", textBody: "Body"), options)?.Code);
        Assert.Equal("MISSING_BODY", MessageValidator.Validate(new SnappyMailMessage(validFrom, [validTo], subject: "Hi"), options)?.Code);
        Assert.Equal("INVALID_TIMEOUT", MessageValidator.Validate(new SnappyMailMessage(validFrom, [validTo], subject: "Hi", textBody: "Body", timeoutOverride: TimeSpan.Zero), options)?.Code);
        Assert.Equal("INVALID_HEADER_NAME", MessageValidator.Validate(new SnappyMailMessage(validFrom, [validTo], subject: "Hi", textBody: "Body", headers: new Dictionary<string, string> { ["Bad:Header"] = "v" }), options)?.Code);
        Assert.Equal("ATTACHMENT_LIMIT_EXCEEDED", MessageValidator.Validate(new SnappyMailMessage(validFrom, [validTo], subject: "Hi", textBody: "Body", attachments: [new SnappyMailAttachment("a.bin", SamplePdfBytes)]), options)?.Code);
        Assert.Null(MessageValidator.Validate(new SnappyMailMessage(validFrom, [validTo], subject: "Hi", textBody: "Body"), options));
    }

    [Fact]
    public void OptionsValidators_DetectInvalidConfigurationAndAcceptValidDefaults()
    {
        SnappyMailOptionsValidator coreValidator = new();
        Assert.True(coreValidator.Validate(null, new SnappyMailOptions()).Succeeded);

        SnappyMailOptions badCore = new()
        {
            DefaultFrom = new SnappyMailAddress("bad"),
            DefaultReplyTo = new SnappyMailAddress("bad"),
            Timeout = TimeSpan.Zero,
            MaxAttachmentBytes = -1
        };
        badCore.Retry.MaxRetries = -1;
        badCore.Retry.BaseDelay = TimeSpan.FromSeconds(5);
        badCore.Retry.MaxDelay = TimeSpan.FromSeconds(1);
        badCore.Sandbox.RedirectAllTo = new SnappyMailAddress("bad");
        badCore.Sandbox.OriginalRecipientsHeaderName = " ";
        Assert.True(coreValidator.Validate(null, badCore).Failed);

        SnappyMailCaptureOptionsValidator captureValidator = new();
        Assert.True(captureValidator.Validate(null, new SnappyMailCaptureOptions()).Succeeded);
        Assert.True(captureValidator.Validate(null, new SnappyMailCaptureOptions { MaxCapturedMessages = 0, ProviderName = "" }).Failed);

        ResendOptionsValidator resendValidator = new();
        Assert.True(resendValidator.Validate(null, new ResendOptions { ApiKey = "re_test" }).Succeeded);
        Assert.True(resendValidator.Validate(null, new ResendOptions { ApiKey = "", BaseUrl = new Uri("/rel", UriKind.Relative), ProviderName = "" }).Failed);

        PostmarkOptionsValidator postmarkValidator = new();
        Assert.True(postmarkValidator.Validate(null, new PostmarkOptions { ServerToken = "pm_test" }).Succeeded);
        Assert.True(postmarkValidator.Validate(null, new PostmarkOptions { ServerToken = "", MessageStream = "", BaseUrl = new Uri("/rel", UriKind.Relative), ProviderName = "" }).Failed);

        MailKitSmtpOptionsValidator smtpValidator = new();
        Assert.True(smtpValidator.Validate(null, new MailKitSmtpOptions { Host = "smtp.example.com", Port = 587 }).Succeeded);
        Assert.True(smtpValidator.Validate(null, new MailKitSmtpOptions
        {
            Host = "",
            Port = 70000,
            SocketTimeout = TimeSpan.Zero,
            OAuth2AccessTokenFactory = static _ => ValueTask.FromResult("tok"),
            ProviderName = ""
        }).Failed);
    }

    [Fact]
    public void SnappyMailSendException_FormatsResultDetails()
    {
        SnappyMailResult failed = SnappyMailResult.Failed(
            "Resend",
            new SnappyMailError(SnappyMailErrorKind.PermanentFailure, "Invalid domain"),
            attemptsMade: 1,
            wasRedirected: false,
            wasBlocked: false,
            failoverUsed: false,
            duration: TimeSpan.FromMilliseconds(12));

        SnappyMailSendException ex = new(failed);
        Assert.Same(failed, ex.Result);
        Assert.Contains("Resend", ex.Message, StringComparison.Ordinal);
        Assert.Contains("PermanentFailure", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Invalid domain", ex.Message, StringComparison.Ordinal);

        Assert.Equal("Failed to send email.", new SnappyMailSendException().Message);
        Assert.Equal("custom", new SnappyMailSendException("custom").Message);
        Assert.Equal("inner", new SnappyMailSendException("wrap", new InvalidOperationException("inner")).InnerException?.Message);
    }
}
