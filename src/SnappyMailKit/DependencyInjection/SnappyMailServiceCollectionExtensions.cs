using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Configuration;
using SnappyMailKit.Pipeline;
using SnappyMailKit.Senders;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Dependency injection registration extensions for SnappyMailKit.
/// </summary>
public static class SnappyMailServiceCollectionExtensions
{
    /// <summary>
    /// Registers SnappyMailKit core services, validation, AI-era guardrails, and observability.
    /// Chain a sender such as <c>.UseInMemoryCapture()</c>, <c>.UseResend(...)</c>, <c>.UsePostmark(...)</c>, or <c>.UseMailKitSmtp(...)</c>.
    /// Multiple chained senders run in registration order for automatic failover.
    /// </summary>
    /// <param name="services">The dependency injection service collection.</param>
    /// <param name="configure">Optional callback to configure <see cref="SnappyMailOptions"/>.</param>
    /// <returns>An <see cref="ISnappyMailBuilder"/> for registering senders, templates, and interceptors.</returns>
    public static ISnappyMailBuilder AddSnappyMailKit(
        this IServiceCollection services,
        Action<SnappyMailOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        OptionsBuilder<SnappyMailOptions> optionsBuilder = services.AddOptions<SnappyMailOptions>();
        if (configure is not null)
        {
            optionsBuilder.Configure(configure);
        }

        optionsBuilder.ValidateOnStart();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<SnappyMailOptions>, SnappyMailOptionsValidator>());
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ISnappyMailTemplateRenderer, SimpleTokenTemplateRenderer>();
        services.TryAddSingleton<SnappyMailDispatcher>();
        services.TryAddSingleton<ISnappyMail, SnappyMailClient>();

        return new SnappyMailBuilder(services);
    }

    private sealed class SnappyMailBuilder(IServiceCollection services) : ISnappyMailBuilder
    {
        public IServiceCollection Services { get; } = services;

        public ISnappyMailBuilder UseInMemoryCapture(Action<SnappyMailCaptureOptions>? configure = null)
        {
            OptionsBuilder<SnappyMailCaptureOptions> optionsBuilder = Services.AddOptions<SnappyMailCaptureOptions>();
            if (configure is not null)
            {
                optionsBuilder.Configure(configure);
            }

            optionsBuilder.ValidateOnStart();

            Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<SnappyMailCaptureOptions>, SnappyMailCaptureOptionsValidator>());
            Services.TryAddSingleton<InMemoryMailCapture>();
            Services.TryAddSingleton<ISnappyMailCapture>(static sp => sp.GetRequiredService<InMemoryMailCapture>());
            Services.AddSingleton<ISnappyMailSender>(static sp => sp.GetRequiredService<InMemoryMailCapture>());
            return this;
        }

        public ISnappyMailBuilder UseResend(Action<ResendOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            Services.AddOptions<ResendOptions>()
                .Configure(configure)
                .ValidateOnStart();

            Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<ResendOptions>, ResendOptionsValidator>());
            Services.AddHttpClient(SnappyMailHttpClients.Resend);
            Services.AddSingleton<ISnappyMailSender, ResendMailSender>();
            return this;
        }

        public ISnappyMailBuilder UsePostmark(Action<PostmarkOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            Services.AddOptions<PostmarkOptions>()
                .Configure(configure)
                .ValidateOnStart();

            Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<PostmarkOptions>, PostmarkOptionsValidator>());
            Services.AddHttpClient(SnappyMailHttpClients.Postmark);
            Services.AddSingleton<ISnappyMailSender, PostmarkMailSender>();
            return this;
        }

        public ISnappyMailBuilder AddSender<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSender>()
            where TSender : class, ISnappyMailSender
        {
            Services.AddSingleton<ISnappyMailSender, TSender>();
            return this;
        }

        public ISnappyMailBuilder AddInterceptor<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TInterceptor>()
            where TInterceptor : class, ISnappyMailInterceptor
        {
            Services.AddSingleton<ISnappyMailInterceptor, TInterceptor>();
            return this;
        }

        public ISnappyMailBuilder UseTemplateRenderer<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TRenderer>()
            where TRenderer : class, ISnappyMailTemplateRenderer
        {
            Services.Replace(ServiceDescriptor.Singleton<ISnappyMailTemplateRenderer, TRenderer>());
            return this;
        }
    }
}
