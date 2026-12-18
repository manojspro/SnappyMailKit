using Microsoft.Extensions.DependencyInjection;
using SnappyMailKit.Abstractions;
using SnappyMailKit.MailKit;
using SnappyMailKit.Models;
using SnappyMailKit.Senders;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddSnappyMailKit_RegistersAllBuiltInProvidersInOrder()
    {
        ServiceCollection services = new();
        services
            .AddSnappyMailKit(o => o.DefaultFrom = new SnappyMailAddress("noreply@myapp.com"))
            .UseInMemoryCapture()
            .UseResend(o => o.ApiKey = "re_test")
            .UsePostmark(o => o.ServerToken = "pm_test")
            .UseMailKitSmtp(o =>
            {
                o.Host = "smtp.example.com";
                o.Port = 587;
                o.Security = MailKitSmtpSecurity.StartTls;
            })
            .AddSender<CustomTestSender>()
            .UseTemplateRenderer<UppercaseTemplateRenderer>();

        using ServiceProvider sp = services.BuildServiceProvider();

        IReadOnlyList<ISnappyMailSender> senders = [.. sp.GetServices<ISnappyMailSender>()];
        Assert.Equal(5, senders.Count);
        Assert.IsType<InMemoryMailCapture>(senders[0]);
        Assert.IsType<ResendMailSender>(senders[1]);
        Assert.IsType<PostmarkMailSender>(senders[2]);
        Assert.IsType<MailKitSmtpSender>(senders[3]);
        Assert.IsType<CustomTestSender>(senders[4]);

        ISnappyMailTemplateRenderer renderer = sp.GetRequiredService<ISnappyMailTemplateRenderer>();
        Assert.IsType<UppercaseTemplateRenderer>(renderer);
    }

    private sealed class CustomTestSender : ISnappyMailSender
    {
        public string ProviderName => "Custom";

        public ValueTask<SnappyMailSendAttemptResult> SendOnceAsync(
            SnappyMailMessage message,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(SnappyMailSendAttemptResult.Succeeded(ProviderName, "custom_1"));
        }
    }

    private sealed class UppercaseTemplateRenderer : ISnappyMailTemplateRenderer
    {
        public string Render(string templateText, IReadOnlyDictionary<string, string?> values, bool htmlEncode = true)
        {
            return templateText.ToUpperInvariant();
        }
    }
}
