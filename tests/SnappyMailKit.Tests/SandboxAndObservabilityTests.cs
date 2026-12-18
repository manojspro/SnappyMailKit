using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Models;
using SnappyMailKit.Observability;
using SnappyMailKit.Pipeline;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class SandboxAndObservabilityTests
{
    [Fact]
    public void IsDomainAllowed_SupportsExactAndWildcardSubdomainsWithoutSpoofing()
    {
        HashSet<string> allowed = new(StringComparer.OrdinalIgnoreCase) { "mycompany.com", "*.staging.app" };

        Assert.True(SandboxGuardrail.IsDomainAllowed("MYCOMPANY.COM", allowed));
        Assert.True(SandboxGuardrail.IsDomainAllowed("qa.staging.app", allowed));
        Assert.False(SandboxGuardrail.IsDomainAllowed("staging.app", allowed));
        Assert.False(SandboxGuardrail.IsDomainAllowed("evilmycompany.com", allowed));
        Assert.False(SandboxGuardrail.IsDomainAllowed("", allowed));
    }

    [Fact]
    public async Task Sandbox_BlocksUnauthorizedRecipientWhenRedirectIsNotSet()
    {
        long blockedCount = 0;
        using MeterListener listener = CreateListener(
            (instrument, measurement, _, _) =>
            {
                if (instrument.Name == "snappymailkit.emails.blocked")
                {
                    Interlocked.Add(ref blockedCount, measurement);
                }
            });

        ServiceCollection services = new();
        services
            .AddSnappyMailKit(o =>
            {
                o.DefaultFrom = new SnappyMailAddress("noreply@mycompany.com");
                o.Sandbox.AllowedRecipientDomains.Add("mycompany.com");
            })
            .UseInMemoryCapture();

        await using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();
        ISnappyMailCapture capture = sp.GetRequiredService<ISnappyMailCapture>();

        SnappyMailResult blocked = await mail
            .To("employee@mycompany.com")
            .Bcc("realcustomer@gmail.com")
            .Subject("AI Draft")
            .Text("Oops")
            .SendAsync();

        Assert.False(blocked.IsSuccess);
        Assert.True(blocked.WasBlocked);
        Assert.Equal(SnappyMailErrorKind.SandboxBlocked, blocked.Error?.Kind);
        Assert.Equal(0, capture.Count);
        Assert.True(Interlocked.Read(ref blockedCount) >= 1);

        SnappyMailResult allowed = await mail
            .To("employee@mycompany.com")
            .Subject("Internal")
            .Text("OK")
            .SendAsync();

        Assert.True(allowed.IsSuccess);
        Assert.False(allowed.WasBlocked);
        Assert.Equal(1, capture.Count);
    }

    [Fact]
    public async Task Sandbox_RedirectsUnauthorizedRecipientsAndPreservesOriginalsInHeader()
    {
        string providerTag = $"Capture_{Guid.NewGuid():N}";
        long sandboxedCount = 0;
        long sentCount = 0;

        using MeterListener listener = CreateListener(
            (instrument, measurement, tags, _) =>
            {
                if (HasTag(tags, "provider", providerTag))
                {
                    if (instrument.Name == "snappymailkit.emails.sandboxed")
                    {
                        Interlocked.Add(ref sandboxedCount, measurement);
                    }
                    else if (instrument.Name == "snappymailkit.emails.sent")
                    {
                        Interlocked.Add(ref sentCount, measurement);
                    }
                }
            });

        ServiceCollection services = new();
        services
            .AddSnappyMailKit(o =>
            {
                o.DefaultFrom = new SnappyMailAddress("noreply@mycompany.com");
                o.Sandbox.AllowedRecipientDomains.Add("mycompany.com");
                o.Sandbox.RedirectAllTo = new SnappyMailAddress("qa@mycompany.com", "QA Inbox");
            })
            .UseInMemoryCapture(c => c.ProviderName = providerTag);

        await using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();
        ISnappyMailCapture capture = sp.GetRequiredService<ISnappyMailCapture>();

        SnappyMailResult result = await mail
            .To("customer@external.com")
            .Cc("partner@other.org")
            .Subject("Receipt")
            .Text("Hello")
            .SendAsync();

        Assert.True(result.IsSuccess);
        Assert.True(result.WasRedirected);
        Assert.Equal("qa@mycompany.com", capture.Last?.Message.To[0].Address);
        Assert.Empty(capture.Last!.Message.Cc);
        Assert.Equal("customer@external.com, partner@other.org", capture.Last.Message.Headers["X-SnappyMail-Original-Recipients"]);
        Assert.Equal(1, Interlocked.Read(ref sandboxedCount));
        Assert.Equal(1, Interlocked.Read(ref sentCount));
    }

    [Fact]
    public async Task Sandbox_UnconditionalRedirectAllTo_DivertsAllEmails()
    {
        ServiceCollection services = new();
        services
            .AddSnappyMailKit(o =>
            {
                o.DefaultFrom = new SnappyMailAddress("noreply@mycompany.com");
                o.Sandbox.RedirectAllTo = new SnappyMailAddress("devbox@local.test");
            })
            .UseInMemoryCapture();

        await using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();
        ISnappyMailCapture capture = sp.GetRequiredService<ISnappyMailCapture>();

        SnappyMailResult result = await mail
            .To("anyone@example.com")
            .Subject("Dev Test")
            .Text("Safe")
            .SendAsync();

        Assert.True(result.WasRedirected);
        Assert.Equal("devbox@local.test", capture.Last?.Message.To[0].Address);
    }

    [Fact]
    public async Task Interceptor_TransformsMessageBeforeSendAndReceivesPostSendResult()
    {
        RecordingInterceptor interceptor = new();
        ServiceCollection services = new();
        services.AddSingleton<ISnappyMailInterceptor>(interceptor);
        services
            .AddSnappyMailKit(o => o.DefaultFrom = new SnappyMailAddress("noreply@myapp.com"))
            .UseInMemoryCapture();

        await using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();
        ISnappyMailCapture capture = sp.GetRequiredService<ISnappyMailCapture>();

        SnappyMailResult result = await mail
            .To("user@example.com")
            .Subject("Original")
            .Text("Hello")
            .SendAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal("[INTERCEPTED] Original", capture.Last?.Message.Subject);
        Assert.True(interceptor.PostSendCalled);
        Assert.True(interceptor.LastResult?.IsSuccess);
    }

    private static MeterListener CreateListener(MeasurementCallback<long> onLong)
    {
        MeterListener listener = new()
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Meter.Name == SnappyMailDiagnostics.MeterName)
                {
                    l.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>(onLong);
        listener.Start();
        return listener;
    }

    private static bool HasTag(ReadOnlySpan<KeyValuePair<string, object?>> tags, string key, string expected)
    {
        foreach (KeyValuePair<string, object?> tag in tags)
        {
            if (tag.Key == key && string.Equals(tag.Value?.ToString(), expected, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class RecordingInterceptor : ISnappyMailInterceptor
    {
        public bool PostSendCalled { get; private set; }
        public SnappyMailResult? LastResult { get; private set; }

        public ValueTask<SnappyMailMessage> OnSendingAsync(SnappyMailMessage message, CancellationToken cancellationToken = default)
        {
            SnappyMailMessage rewritten = new(
                message.From,
                message.To,
                message.Cc,
                message.Bcc,
                message.ReplyTo,
                $"[INTERCEPTED] {message.Subject}",
                message.HtmlBody,
                message.TextBody,
                message.Priority,
                message.Headers,
                message.Tags,
                message.Attachments,
                message.TimeoutOverride);
            return ValueTask.FromResult(rewritten);
        }

        public ValueTask OnSentAsync(SnappyMailMessage message, SnappyMailResult result, CancellationToken cancellationToken = default)
        {
            PostSendCalled = true;
            LastResult = result;
            return ValueTask.CompletedTask;
        }
    }
}
