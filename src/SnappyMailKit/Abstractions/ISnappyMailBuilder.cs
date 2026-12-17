using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using SnappyMailKit.Configuration;

namespace SnappyMailKit.Abstractions;

/// <summary>
/// Fluent dependency injection builder for configuring SnappyMailKit senders, templates, and interceptors.
/// Senders registered via this builder execute in registration order for automatic failover.
/// </summary>
public interface ISnappyMailBuilder
{
    /// <summary>Gets the underlying <see cref="IServiceCollection"/>.</summary>
    IServiceCollection Services { get; }

    /// <summary>Registers the built-in thread-safe in-memory inbox capture sender for Dev and automated tests.</summary>
    /// <param name="configure">Optional callback to customize capture limits or provider name.</param>
    /// <returns>The same <see cref="ISnappyMailBuilder"/> for chaining.</returns>
    ISnappyMailBuilder UseInMemoryCapture(Action<SnappyMailCaptureOptions>? configure = null);

    /// <summary>Registers the built-in zero-SDK Resend HTTP sender.</summary>
    /// <param name="configure">Callback configuring <see cref="ResendOptions"/>.</param>
    /// <returns>The same <see cref="ISnappyMailBuilder"/> for chaining.</returns>
    ISnappyMailBuilder UseResend(Action<ResendOptions> configure);

    /// <summary>Registers the built-in zero-SDK Postmark HTTP sender.</summary>
    /// <param name="configure">Callback configuring <see cref="PostmarkOptions"/>.</param>
    /// <returns>The same <see cref="ISnappyMailBuilder"/> for chaining.</returns>
    ISnappyMailBuilder UsePostmark(Action<PostmarkOptions> configure);

    /// <summary>Registers a custom <see cref="ISnappyMailSender"/> implementation in the ordered failover pipeline.</summary>
    /// <typeparam name="TSender">The concrete sender type.</typeparam>
    /// <returns>The same <see cref="ISnappyMailBuilder"/> for chaining.</returns>
    ISnappyMailBuilder AddSender<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSender>()
        where TSender : class, ISnappyMailSender;

    /// <summary>Registers a custom <see cref="ISnappyMailInterceptor"/> middleware hook.</summary>
    /// <typeparam name="TInterceptor">The concrete interceptor type.</typeparam>
    /// <returns>The same <see cref="ISnappyMailBuilder"/> for chaining.</returns>
    ISnappyMailBuilder AddInterceptor<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TInterceptor>()
        where TInterceptor : class, ISnappyMailInterceptor;

    /// <summary>Replaces the default zero-dependency token template renderer with a custom implementation.</summary>
    /// <typeparam name="TRenderer">The concrete template renderer type.</typeparam>
    /// <returns>The same <see cref="ISnappyMailBuilder"/> for chaining.</returns>
    ISnappyMailBuilder UseTemplateRenderer<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TRenderer>()
        where TRenderer : class, ISnappyMailTemplateRenderer;
}
