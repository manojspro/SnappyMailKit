using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Models;
using SnappyMailKit.Pipeline;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class FluentDraftAndCaptureTests
{
    private static readonly byte[] ImageBytes = [1, 2, 3];

    [Fact]
    public void DraftBuilder_IsImmutableAndDoesNotLeakStateAcrossBranches()
    {
        ServiceCollection services = new();
        services
            .AddSnappyMailKit(o => o.DefaultFrom = new SnappyMailAddress("noreply@myapp.com", "MyApp"))
            .UseInMemoryCapture();

        using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();

        ISnappyMailDraft baseDraft = mail.Subject("Shared Subject").Text("Shared Body");
        SnappyMailMessage msgA = baseDraft
            .To("alice@example.com", "Alice")
            .Cc("cc@example.com")
            .Bcc("bcc@example.com")
            .ReplyTo("help@example.com")
            .Priority(SnappyMailPriority.High)
            .Header("X-Tenant", "A")
            .Tag("alpha")
            .Attach("note.txt", Encoding.UTF8.GetBytes("hello"), "text/plain")
            .AttachInline("logo.png", ImageBytes, "image/png", "logo-cid")
            .WithTimeout(TimeSpan.FromSeconds(5))
            .Build();

        SnappyMailMessage msgB = baseDraft
            .From("custom@myapp.com", "Custom")
            .To("bob@example.com")
            .To(new SnappyMailAddress("carol@example.com"))
            .Build();

        Assert.Single(msgA.To);
        Assert.Equal("alice@example.com", msgA.To[0].Address);
        Assert.Single(msgA.Cc);
        Assert.Single(msgA.Bcc);
        Assert.Single(msgA.ReplyTo);
        Assert.Equal(SnappyMailPriority.High, msgA.Priority);
        Assert.Equal("A", msgA.Headers["X-Tenant"]);
        Assert.Single(msgA.Tags);
        Assert.Equal(2, msgA.Attachments.Count);
        Assert.False(msgA.Attachments[0].IsInline);
        Assert.True(msgA.Attachments[1].IsInline);
        Assert.Equal(TimeSpan.FromSeconds(5), msgA.TimeoutOverride);

        Assert.Equal("custom@myapp.com", msgB.From?.Address);
        Assert.Equal(2, msgB.To.Count);
        Assert.Empty(msgB.Cc);
        Assert.Empty(msgB.Bcc);
        Assert.Empty(msgB.Attachments);
    }

    [Fact]
    public void SimpleTokenTemplateRenderer_HandlesEncodingCaseMissingAndUnclosedTokens()
    {
        SimpleTokenTemplateRenderer renderer = new();
        Dictionary<string, string?> values = new()
        {
            ["Name"] = "<b>Manoj</b>",
            ["Empty"] = null
        };

        string html = renderer.Render("Hi {{ name }}, {{Empty}}, {{Missing}}, {{Unclosed", values, htmlEncode: true);
        Assert.Equal("Hi &lt;b&gt;Manoj&lt;/b&gt;, , {{Missing}}, {{Unclosed", html);

        string plain = renderer.Render("Hi {{Name}}!", values, htmlEncode: false);
        Assert.Equal("Hi <b>Manoj</b>!", plain);

        Assert.Equal("No tokens here", renderer.Render("No tokens here", values));
    }

    [Fact]
    public async Task InMemoryMailCapture_SupportsFindClearAndBoundedEviction()
    {
        FakeTimeProvider fakeTime = new(new DateTimeOffset(2026, 12, 18, 6, 0, 0, TimeSpan.Zero));
        ServiceCollection services = new();
        services.AddSingleton<TimeProvider>(fakeTime);
        services
            .AddSnappyMailKit(o => o.DefaultFrom = new SnappyMailAddress("noreply@myapp.com"))
            .UseInMemoryCapture(c => c.MaxCapturedMessages = 2);

        await using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();
        ISnappyMailCapture capture = sp.GetRequiredService<ISnappyMailCapture>();

        await mail.To("one@example.com").Subject("Order #1").Text("1").SendOrThrowAsync();
        fakeTime.Advance(TimeSpan.FromSeconds(10));
        await mail.To("two@example.com").Subject("Order #2").HtmlTemplate("<p>{{X}}</p>", new Dictionary<string, string?> { ["X"] = "<ok>" }).SendOrThrowAsync();
        fakeTime.Advance(TimeSpan.FromSeconds(10));
        await mail.To("three@example.com").Subject("Invoice #3").TextTemplate("Hi {{U}}", new Dictionary<string, string?> { ["U"] = "Sam" }).SendOrThrowAsync();

        Assert.Equal(2, capture.Count);
        Assert.Equal("Order #2", capture.Sent[0].Message.Subject);
        Assert.Equal("Invoice #3", capture.Last?.Message.Subject);
        Assert.Equal(fakeTime.GetUtcNow(), capture.Last?.CapturedAt);

        Assert.Empty(capture.FindByRecipient("one@example.com"));
        Assert.Single(capture.FindByRecipient("TWO@example.com"));
        Assert.Single(capture.FindBySubject("invoice"));
        Assert.Equal("<p>&lt;ok&gt;</p>", capture.FindByRecipient("two@example.com")[0].Message.HtmlBody);
        Assert.Equal("Hi Sam", capture.Last?.Message.TextBody);

        capture.Clear();
        Assert.Equal(0, capture.Count);
        Assert.Null(capture.Last);
    }

    [Fact]
    public async Task SendOrThrowAsync_ThrowsSnappyMailSendExceptionOnValidationFailure()
    {
        ServiceCollection services = new();
        services.AddSnappyMailKit().UseInMemoryCapture();

        await using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();

        SnappyMailSendException ex = await Assert.ThrowsAsync<SnappyMailSendException>(
            async () => await mail.To("user@example.com").SendOrThrowAsync());

        Assert.Equal(SnappyMailErrorKind.Validation, ex.Result?.Error?.Kind);
    }

    [Fact]
    public async Task SingletonClient_IsThreadSafeAcrossConcurrentSends()
    {
        ServiceCollection services = new();
        services
            .AddSnappyMailKit(o => o.DefaultFrom = new SnappyMailAddress("noreply@myapp.com"))
            .UseInMemoryCapture();

        await using ServiceProvider sp = services.BuildServiceProvider();
        ISnappyMail mail = sp.GetRequiredService<ISnappyMail>();
        ISnappyMailCapture capture = sp.GetRequiredService<ISnappyMailCapture>();

        Task[] sends = [.. Enumerable.Range(0, 50).Select(i =>
            mail.To($"user{i}@example.com").Subject($"Msg {i}").Text($"Body {i}").SendAsync().AsTask())];

        await Task.WhenAll(sends);

        Assert.Equal(50, capture.Count);
        Assert.Equal(50, capture.Sent.Select(static m => m.Message.To[0].Address).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}
