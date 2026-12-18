using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SnappyMailKit.Abstractions;
using SnappyMailKit.MailKit;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Dependency injection extensions for registering the MailKit 5.1+ SMTP transport with SnappyMailKit.
/// </summary>
public static class MailKitSmtpBuilderExtensions
{
    /// <summary>
    /// Registers the MailKit 5.1+ SMTP sender in the SnappyMailKit ordered failover pipeline.
    /// </summary>
    /// <param name="builder">The SnappyMailKit DI builder.</param>
    /// <param name="configure">Callback configuring <see cref="MailKitSmtpOptions"/>.</param>
    /// <returns>The same <see cref="ISnappyMailBuilder"/> for chaining.</returns>
    public static ISnappyMailBuilder UseMailKitSmtp(
        this ISnappyMailBuilder builder,
        Action<MailKitSmtpOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configure);

        builder.Services.AddOptions<MailKitSmtpOptions>()
            .Configure(configure)
            .ValidateOnStart();

        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<MailKitSmtpOptions>, MailKitSmtpOptionsValidator>());
        builder.Services.AddSingleton<ISnappyMailSender, MailKitSmtpSender>();
        return builder;
    }
}
