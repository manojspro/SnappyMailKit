using System.Diagnostics.CodeAnalysis;
using SnappyMailKit.Models;

namespace SnappyMailKit.Abstractions;

/// <summary>
/// Thread-safe singleton entry point for composing and sending emails with SnappyMailKit.
/// </summary>
public interface ISnappyMail
{
    /// <summary>Creates a fresh, empty immutable email draft.</summary>
    /// <returns>A new <see cref="ISnappyMailDraft"/>.</returns>
    ISnappyMailDraft Create();

    /// <summary>Starts a new immutable email draft with the specified primary recipient.</summary>
    /// <param name="emailAddress">The recipient email address.</param>
    /// <param name="displayName">An optional display name.</param>
    /// <returns>A new <see cref="ISnappyMailDraft"/>.</returns>
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Fluent email API intentionally uses 'To' for primary recipients.")]
    ISnappyMailDraft To(string emailAddress, string? displayName = null);

    /// <summary>Starts a new immutable email draft with one or more primary recipients.</summary>
    /// <param name="addresses">Primary recipients.</param>
    /// <returns>A new <see cref="ISnappyMailDraft"/>.</returns>
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Fluent email API intentionally uses 'To' for primary recipients.")]
    ISnappyMailDraft To(params SnappyMailAddress[] addresses);

    /// <summary>Starts a new immutable email draft with an explicit sender address.</summary>
    /// <param name="emailAddress">The sender email address.</param>
    /// <param name="displayName">An optional display name.</param>
    /// <returns>A new <see cref="ISnappyMailDraft"/>.</returns>
    ISnappyMailDraft From(string emailAddress, string? displayName = null);

    /// <summary>Starts a new immutable email draft with the specified subject.</summary>
    /// <param name="subject">The email subject line.</param>
    /// <returns>A new <see cref="ISnappyMailDraft"/>.</returns>
    ISnappyMailDraft Subject(string subject);

    /// <summary>Sends a pre-built <see cref="SnappyMailMessage"/> through the full validation, sandbox, retry, and failover pipeline.</summary>
    /// <param name="message">The immutable message to send.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A strongly typed <see cref="SnappyMailResult"/> receipt.</returns>
    ValueTask<SnappyMailResult> SendAsync(SnappyMailMessage message, CancellationToken cancellationToken = default);

    /// <summary>Sends a pre-built <see cref="SnappyMailMessage"/> and throws <see cref="SnappyMailSendException"/> on failure.</summary>
    /// <param name="message">The immutable message to send.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The successful <see cref="SnappyMailResult"/> receipt.</returns>
    ValueTask<SnappyMailResult> SendOrThrowAsync(SnappyMailMessage message, CancellationToken cancellationToken = default);
}
