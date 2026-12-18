using System.Globalization;
using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Models;

namespace SnappyMailKit.MailKit;

/// <summary>
/// Clean, thread-safe MailKit 5.1+ SMTP transport implementation of <see cref="ISnappyMailSender"/>.
/// </summary>
public sealed class MailKitSmtpSender : ISnappyMailSender
{
    private readonly IOptions<MailKitSmtpOptions> _optionsAccessor;
    private readonly Func<ISmtpClient> _clientFactory;

    /// <summary>
    /// Initializes a new instance of <see cref="MailKitSmtpSender"/>.
    /// </summary>
    /// <param name="optionsAccessor">SMTP configuration options.</param>
    public MailKitSmtpSender(IOptions<MailKitSmtpOptions> optionsAccessor)
        : this(optionsAccessor, static () => new SmtpClient())
    {
    }

    internal MailKitSmtpSender(
        IOptions<MailKitSmtpOptions> optionsAccessor,
        Func<ISmtpClient> clientFactory)
    {
        ArgumentNullException.ThrowIfNull(optionsAccessor);
        ArgumentNullException.ThrowIfNull(clientFactory);

        _optionsAccessor = optionsAccessor;
        _clientFactory = clientFactory;
    }

    /// <inheritdoc />
    public string ProviderName => _optionsAccessor.Value.ProviderName;

    /// <inheritdoc />
    public async ValueTask<SnappyMailSendAttemptResult> SendOnceAsync(
        SnappyMailMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        MailKitSmtpOptions options = _optionsAccessor.Value;
        if (string.IsNullOrWhiteSpace(options.Host))
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.ProviderMisconfigured, "SMTP Host is missing.", "SMTP_NO_HOST"));
        }

        using MimeMessage mimeMessage = MimeMessageMapper.ToMimeMessage(message);
        using ISmtpClient client = _clientFactory();

        client.Timeout = (int)Math.Clamp(options.SocketTimeout.TotalMilliseconds, 1_000, int.MaxValue);
        client.CheckCertificateRevocation = options.CheckCertificateRevocation;

        if (!string.IsNullOrWhiteSpace(options.LocalDomain))
        {
            client.LocalDomain = options.LocalDomain;
        }

        try
        {
            await client.ConnectAsync(
                options.Host,
                options.Port,
                MapSecurity(options.Security),
                cancellationToken).ConfigureAwait(false);

            await AuthenticateAsync(client, options, cancellationToken).ConfigureAwait(false);

            await client.SendAsync(mimeMessage, cancellationToken).ConfigureAwait(false);

            await SafeDisconnectAsync(client).ConfigureAwait(false);

            return SnappyMailSendAttemptResult.Succeeded(options.ProviderName, mimeMessage.MessageId);
        }
        catch (AuthenticationException ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.ProviderMisconfigured, $"SMTP authentication failed: {ex.Message}", "SMTP_AUTH_FAILED", exception: ex));
        }
        catch (SmtpCommandException ex)
        {
            int statusCode = (int)ex.StatusCode;
            SnappyMailErrorKind kind = statusCode is >= 400 and < 500
                ? SnappyMailErrorKind.TransientFailure
                : SnappyMailErrorKind.PermanentFailure;

            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(
                    kind,
                    $"SMTP command rejected ({statusCode}): {ex.Message}",
                    statusCode.ToString(CultureInfo.InvariantCulture),
                    exception: ex));
        }
        catch (SmtpProtocolException ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.TransientFailure, $"SMTP protocol error: {ex.Message}", "SMTP_PROTOCOL_ERROR", exception: ex));
        }
        catch (ServiceNotConnectedException ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.TransientFailure, $"SMTP service disconnected: {ex.Message}", "SMTP_DISCONNECTED", exception: ex));
        }
        catch (IOException ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.TransientFailure, $"SMTP I/O error: {ex.Message}", "SMTP_IO_ERROR", exception: ex));
        }
        catch (SocketException ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                options.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.TransientFailure, $"SMTP socket error: {ex.Message}", "SMTP_SOCKET_ERROR", exception: ex));
        }
    }

    private static async Task AuthenticateAsync(
        ISmtpClient client,
        MailKitSmtpOptions options,
        CancellationToken cancellationToken)
    {
        if (options.OAuth2AccessTokenFactory is not null)
        {
            string accessToken = await options.OAuth2AccessTokenFactory(cancellationToken).ConfigureAwait(false);
            SaslMechanismOAuth2 oauth2 = new(options.Username ?? string.Empty, accessToken);
            await client.AuthenticateAsync(oauth2, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (!string.IsNullOrWhiteSpace(options.Username))
        {
            await client.AuthenticateAsync(options.Username, options.Password ?? string.Empty, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SafeDisconnectAsync(ISmtpClient client)
    {
        if (!client.IsConnected)
        {
            return;
        }

        try
        {
            await client.DisconnectAsync(quit: true, CancellationToken.None).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // Ignore cleanup socket teardown failures after the message was already accepted.
        }
        catch (SocketException)
        {
            // Ignore cleanup socket teardown failures after the message was already accepted.
        }
        catch (SmtpProtocolException)
        {
            // Ignore cleanup protocol errors after the message was already accepted.
        }
    }

    internal static SecureSocketOptions MapSecurity(MailKitSmtpSecurity security)
    {
        return security switch
        {
            MailKitSmtpSecurity.None => SecureSocketOptions.None,
            MailKitSmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
            MailKitSmtpSecurity.StartTls => SecureSocketOptions.StartTls,
            MailKitSmtpSecurity.StartTlsWhenAvailable => SecureSocketOptions.StartTlsWhenAvailable,
            _ => SecureSocketOptions.Auto
        };
    }
}
