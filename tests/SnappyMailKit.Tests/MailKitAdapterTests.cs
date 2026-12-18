using System.Net;
using System.Net.Sockets;
using System.Text;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SnappyMailKit.MailKit;
using SnappyMailKit.Models;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class MailKitAdapterTests
{
    private static readonly byte[] AttachmentBytes = [10, 20, 30];

    private static SnappyMailMessage CreateSampleMessage(SnappyMailPriority priority = SnappyMailPriority.High)
    {
        return new SnappyMailMessage(
            from: new SnappyMailAddress("noreply@myapp.com", "MyApp"),
            to: [new SnappyMailAddress("user@example.com", "Manoj")],
            cc: [new SnappyMailAddress("cc@example.com")],
            bcc: [new SnappyMailAddress("bcc@example.com")],
            replyTo: [new SnappyMailAddress("reply@myapp.com")],
            subject: "SMTP Test",
            htmlBody: "<p>Hi</p>",
            textBody: "Hi",
            priority: priority,
            headers: new Dictionary<string, string> { ["X-Trace"] = "abc" },
            tags: ["transactional"],
            attachments:
            [
                new SnappyMailAttachment("file.bin", AttachmentBytes, "not/valid/mime"),
                new SnappyMailAttachment("logo.png", AttachmentBytes, "image/png", "logo-cid")
            ]);
    }

    [Fact]
    public void MimeMessageMapper_MapsAddressesHeadersTagsPriorityAndAttachments()
    {
        using MimeMessage mime = MimeMessageMapper.ToMimeMessage(CreateSampleMessage(SnappyMailPriority.High));

        Assert.Equal("SMTP Test", mime.Subject);
        Assert.Equal(MessagePriority.Urgent, mime.Priority);
        Assert.Single(mime.From);
        Assert.Single(mime.To);
        Assert.Single(mime.Cc);
        Assert.Single(mime.Bcc);
        Assert.Single(mime.ReplyTo);
        Assert.Equal("abc", mime.Headers["X-Trace"]);
        Assert.Equal("transactional", mime.Headers["X-SnappyMail-Tags"]);
        Assert.Equal("<p>Hi</p>", mime.HtmlBody);
        Assert.Equal("Hi", mime.TextBody);
        Assert.Single(mime.Attachments);

        MimeEntity inlinePart = Assert.Single(mime.BodyParts, static part => part.ContentId == "logo-cid");
        Assert.Equal("image/png", inlinePart.ContentType.MimeType);

        using MimeMessage lowMime = MimeMessageMapper.ToMimeMessage(CreateSampleMessage(SnappyMailPriority.Low));
        Assert.Equal(MessagePriority.NonUrgent, lowMime.Priority);
    }

    [Theory]
    [InlineData(MailKitSmtpSecurity.Auto, SecureSocketOptions.Auto)]
    [InlineData(MailKitSmtpSecurity.None, SecureSocketOptions.None)]
    [InlineData(MailKitSmtpSecurity.SslOnConnect, SecureSocketOptions.SslOnConnect)]
    [InlineData(MailKitSmtpSecurity.StartTls, SecureSocketOptions.StartTls)]
    [InlineData(MailKitSmtpSecurity.StartTlsWhenAvailable, SecureSocketOptions.StartTlsWhenAvailable)]
    public void MapSecurity_MapsAllModes(MailKitSmtpSecurity input, SecureSocketOptions expected)
    {
        Assert.Equal(expected, MailKitSmtpSender.MapSecurity(input));
    }

    [Fact]
    public async Task MailKitSmtpSender_ReturnsMisconfiguredWhenHostIsMissing()
    {
        MailKitSmtpSender sender = new(Options.Create(new MailKitSmtpOptions { Host = "" }));
        SnappyMailSendAttemptResult result = await sender.SendOnceAsync(CreateSampleMessage());

        Assert.False(result.IsSuccess);
        Assert.Equal(SnappyMailErrorKind.ProviderMisconfigured, result.Error?.Kind);
    }

    [Fact]
    public async Task MailKitSmtpSender_SendsSuccessfullyOverLoopbackSmtpWithAuth()
    {
        await using MiniSmtpServer server = await MiniSmtpServer.StartAsync(authResponse: "235 2.7.0 OK", dataResponse: "250 2.0.0 Queued");

        MailKitSmtpSender sender = new(Options.Create(new MailKitSmtpOptions
        {
            Host = "127.0.0.1",
            Port = server.Port,
            Security = MailKitSmtpSecurity.None,
            Username = "demo",
            Password = "secret",
            CheckCertificateRevocation = false,
            LocalDomain = "myapp.local"
        }));

        SnappyMailSendAttemptResult result = await sender.SendOnceAsync(CreateSampleMessage());

        Assert.True(result.IsSuccess);
        Assert.Equal("MailKitSmtp", result.ProviderName);
        Assert.False(string.IsNullOrWhiteSpace(result.MessageId));
        Assert.True(server.ReceivedData);
    }

    [Theory]
    [InlineData("451 4.3.0 Temporary error", SnappyMailErrorKind.TransientFailure)]
    [InlineData("550 5.1.1 Mailbox unavailable", SnappyMailErrorKind.PermanentFailure)]
    public async Task MailKitSmtpSender_ClassifiesSmtpCommandErrors(string dataResponse, SnappyMailErrorKind expectedKind)
    {
        await using MiniSmtpServer server = await MiniSmtpServer.StartAsync(authResponse: null, dataResponse: dataResponse);

        MailKitSmtpSender sender = new(Options.Create(new MailKitSmtpOptions
        {
            Host = "127.0.0.1",
            Port = server.Port,
            Security = MailKitSmtpSecurity.None,
            CheckCertificateRevocation = false
        }));

        SnappyMailSendAttemptResult result = await sender.SendOnceAsync(CreateSampleMessage());

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedKind, result.Error?.Kind);
    }

    [Fact]
    public async Task MailKitSmtpSender_MapsAuthenticationFailureToProviderMisconfigured()
    {
        await using MiniSmtpServer server = await MiniSmtpServer.StartAsync(authResponse: "535 5.7.8 Bad credentials", dataResponse: "250 OK");

        MailKitSmtpSender sender = new(Options.Create(new MailKitSmtpOptions
        {
            Host = "127.0.0.1",
            Port = server.Port,
            Security = MailKitSmtpSecurity.None,
            Username = "demo",
            Password = "wrong",
            CheckCertificateRevocation = false
        }));

        SnappyMailSendAttemptResult result = await sender.SendOnceAsync(CreateSampleMessage());

        Assert.False(result.IsSuccess);
        Assert.Equal(SnappyMailErrorKind.ProviderMisconfigured, result.Error?.Kind);
    }

    private sealed class MiniSmtpServer : IAsyncDisposable
    {
        private readonly TcpListener _listener;
        private readonly CancellationTokenSource _cts = new();
        private readonly Task _serverTask;

        private MiniSmtpServer(TcpListener listener, string? authResponse, string dataResponse)
        {
            _listener = listener;
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            _serverTask = Task.Run(() => ServeOneAsync(authResponse, dataResponse, _cts.Token));
        }

        public int Port { get; }
        public bool ReceivedData { get; private set; }

        public static Task<MiniSmtpServer> StartAsync(string? authResponse, string dataResponse)
        {
            TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            return Task.FromResult(new MiniSmtpServer(listener, authResponse, dataResponse));
        }

        private async Task ServeOneAsync(string? authResponse, string dataResponse, CancellationToken ct)
        {
            try
            {
                using TcpClient client = await _listener.AcceptTcpClientAsync(ct);
                await using NetworkStream stream = client.GetStream();
                using StreamReader reader = new(stream, Encoding.ASCII, leaveOpen: true);
                using StreamWriter writer = new(stream, Encoding.ASCII, leaveOpen: true)
                {
                    AutoFlush = true,
                    NewLine = "\r\n"
                };

                await writer.WriteLineAsync("220 localhost ESMTP ready");

                while (!ct.IsCancellationRequested)
                {
                    string? line = await reader.ReadLineAsync(ct);
                    if (line is null)
                    {
                        break;
                    }

                    if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) ||
                        line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("250-localhost");
                        if (authResponse is not null)
                        {
                            await writer.WriteLineAsync("250-AUTH PLAIN");
                        }

                        await writer.WriteLineAsync("250 SIZE 10485760");
                    }
                    else if (line.StartsWith("AUTH", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync(authResponse ?? "502 Not implemented");
                    }
                    else if (line.StartsWith("MAIL FROM", StringComparison.OrdinalIgnoreCase) ||
                             line.StartsWith("RCPT TO", StringComparison.OrdinalIgnoreCase) ||
                             line.StartsWith("RSET", StringComparison.OrdinalIgnoreCase) ||
                             line.StartsWith("NOOP", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("250 OK");
                    }
                    else if (line.Equals("DATA", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                        while (true)
                        {
                            string? dataLine = await reader.ReadLineAsync(ct);
                            if (dataLine is null || dataLine == ".")
                            {
                                break;
                            }
                        }

                        ReceivedData = true;
                        await writer.WriteLineAsync(dataResponse);
                    }
                    else if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("221 Bye");
                        break;
                    }
                    else
                    {
                        await writer.WriteLineAsync("250 OK");
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (SocketException)
            {
            }
            catch (IOException)
            {
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _cts.CancelAsync();
            _listener.Stop();
            try
            {
                await _serverTask.WaitAsync(TimeSpan.FromSeconds(2));
            }
            catch (TimeoutException)
            {
            }

            _cts.Dispose();
        }
    }
}
