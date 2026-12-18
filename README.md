# SnappyMailKit

**Snappy, lightweight, Powerful Native AOT email kit for .NET — the modern FluentEmail alternative with 1-line DI, safe Dev/Test inbox capture, AI-agent recipient guardrails, retries, automatic provider failover, OpenTelemetry metrics, and pluggable MailKit 5 SMTP & zero-SDK HTTP senders.**

[![NuGet: SnappyMailKit](https://img.shields.io/nuget/v/SnappyMailKit.svg?label=SnappyMailKit)](https://www.nuget.org/packages/SnappyMailKit)
[![NuGet: SnappyMailKit.MailKit](https://img.shields.io/nuget/v/SnappyMailKit.MailKit.svg?label=SnappyMailKit.MailKit)](https://www.nuget.org/packages/SnappyMailKit.MailKit)
[![CI](https://github.com/manojspro/SnappyMailKit/actions/workflows/ci.yml/badge.svg)](https://github.com/manojspro/SnappyMailKit/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](./LICENSE)

**Docs & Guides:** [https://mprifact-hub.pages.dev/nuget/snappy-mail-kit](https://mprifact-hub.pages.dev/nuget/snappy-mail-kit) · **GitHub:** [manojspro/SnappyMailKit](https://github.com/manojspro/SnappyMailKit)

---

## Install

```bash
dotnet add package SnappyMailKit
```

---

## Why SnappyMailKit?

MailKit is widely considered the gold standard for SMTP in .NET, yet sending a transactional email cleanly usually means repeating ~25+ lines of `MimeMessage`, `BodyBuilder`, DI setup, retries, timeouts, and test mocks. Meanwhile, `FluentEmail` has not published a NuGet update since March 2022 (`v3.0.2`, targeting `.NET Standard 2.0`), and packages such as `FluentEmail.Postmark` were deprecated back in 2020.

**SnappyMailKit** bridges that gap for **`.NET 8`** and **`.NET 10+`** with minimal footprint:

- **Zero third-party dependencies in Core** — depends only on 4 `Microsoft.Extensions.*` packages (`DependencyInjection.Abstractions`, `Http`, `Logging.Abstractions`, `Options`).
- **Native AOT & trimming compatible** — `<IsAotCompatible>true</IsAotCompatible>`, `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`, source-generated `System.Text.Json` contexts, explicit `IValidateOptions<T>` validators, and zero runtime reflection. Verified via `samples/SnappyMailKit.SampleApi` with `JsonSerializerIsReflectionEnabledByDefault=false`.
- **Fixes FluentEmail's silent state-leak bug** — `ISnappyMail` is singleton-safe and spawns an **immutable `ISnappyMailDraft`** per chain, so concurrent HTTP requests and background workers (such as `SnapLiteJob`) avoid mixing recipients or subjects.
- **Consistent `SnappyMail*` naming** — groups public types cleanly in IDE IntelliSense and avoids collisions with `System.Net.Mail`.
- **Non-throwing result receipts** — `SendAsync()` returns `SnappyMailResult` (`IsSuccess`, `MessageId`, `ProviderName`, `AttemptsMade`, `WasRedirected`, `WasBlocked`, `FailoverUsed`, `Duration`, `Error`), plus `.SendOrThrowAsync()` when you prefer `SnappyMailSendException`.
- **Built-in Dev & xUnit inbox capture** — thread-safe, bounded `InMemoryMailCapture` (`ISnappyMailCapture`) lets you assert recipients, subjects, bodies, headers, and attachments in milliseconds with no Docker or Mailpit setup.
- **AI-era safety guardrails** — `AllowedRecipientDomains` (exact or `*.subdomain`) and `RedirectAllTo` help prevent dev boxes, staging servers, and autonomous AI agents from accidentally emailing real customers.
- **Security defaults out of the box** — strips CR/LF/NUL control characters from subjects, display names, headers, tags, and attachment metadata; validates header field names; enforces `MaxAttachmentBytes`; and HTML-encodes `HtmlTemplate` tokens by default.
- **Zero-SDK HTTP senders + MailKit 5 SMTP adapter** — Resend and Postmark ship inside Core via `IHttpClientFactory`; SMTP lives separately in `SnappyMailKit.MailKit` (`MailKit >= 5.1.0`, avoiding legacy BouncyCastle bloat).
- **Retries, timeouts & automatic failover** — exponential backoff with equal jitter, per-attempt timeouts distinguished from caller cancellation, and registration-order failover across providers.
- **Built-in observability** — zero-allocation `[LoggerMessage]` logging and `System.Diagnostics.Metrics` (`MeterName = "SnappyMailKit"`) ready for .NET Aspire and OpenTelemetry.
- **Deterministic testing** — injects `TimeProvider` across retries, timeouts, duration tracking, and capture timestamps for instant `FakeTimeProvider` unit tests.

---

## Honest Comparison

*Capabilities vary by package version and selected adapters; table reflects publicly documented features as of December 2026.*

| Feature | SnappyMailKit | FluentEmail *(last updated 2022)* | Raw MailKit 5 | Vendor SDKs *(SendGrid / Resend)* |
| :--- | :---: | :---: | :---: | :---: |
| **Target Frameworks** | `.NET 8` & `.NET 10` | `.NET Standard 2.0` | `.NET 8` / `.NET 10` / `.NET Fx` | Varies |
| **Core 3rd-Party Dependencies** | **0** | Multiple per adapter | MimeKit | Heavy HTTP/JSON deps |
| **Native AOT & Trim-Safe** | **Yes** (zero reflection) | No | Partial / manual | Often no |
| **1-Line DI + Fluent API** | **Yes** | Yes | No (~25 lines boilerplate) | Partial (vendor-locked) |
| **Singleton-Safe Immutable Builder** | **Yes** (`ISnappyMail` → immutable draft) | No (`IFluentEmail` is mutable/transient) | N/A | Varies |
| **Built-In In-Memory Test Capture** | **Yes** (`ISnappyMailCapture`, 0 Docker) | No (manual mock) | No (needs Mailpit/SMTP4Dev) | No |
| **AI-Era Recipient Sandbox** *(Allowlist + Redirect)* | **Yes** | No | No | No |
| **Header-Injection & Size Guards** | **Yes** (built-in) | No | Partial | Partial |
| **Automatic Multi-Provider Failover** | **Yes** (Resend → Postmark → SMTP) | No | No | No |
| **Retries + Equal Jitter + Timeouts** | **Yes** (`TimeProvider` testable) | No | Manual | Partial |
| **Zero-SDK HTTP Senders (Resend/Postmark)** | **Yes** (built into Core) | Separate / legacy | SMTP only | Locked to 1 vendor |
| **Built-In HTML/Text Templating** | **Yes** (AOT-safe `{{Token}}`, HTML-encoded) | Add-on (`FluentEmail.Razor`) | No | Provider templates |
| **Inline CID & File Attachments** | **Yes** (`AttachInline` / `FromFileAsync`) | Yes | Yes | Varies |
| **OpenTelemetry / Aspire Metrics** | **Yes** (`Meter` + `[LoggerMessage]`) | No | No | No |
| **Full IMAP / POP3 Inbox Reading** | No *(sending focus)* | No | **Yes** | No |

> **When NOT to use SnappyMailKit:** If you need IMAP/POP3 inbox reading, low-level protocol manipulation, or persistent pooled SMTP connections for very high-volume bulk blasts, use **MailKit** directly (or a dedicated relay). For clean, safe, testable transactional email sending in modern .NET apps, use **SnappyMailKit**.

---

## Packages

| Package | Dependencies | Role |
| :--- | :--- | :--- |
| **`SnappyMailKit`** | Only 4 `Microsoft.Extensions.*` abstractions (`0` 3rd-party) | Core fluent builder, validation, sanitization, AI-era sandbox, `InMemoryMailCapture`, retries, failover, Resend/Postmark HTTP senders, token templates, OpenTelemetry metrics |
| **`SnappyMailKit.MailKit`** | `SnappyMailKit` + `MailKit` (`>= 5.1.0`) | Thin SMTP transport adapter with STARTTLS/SSL, timeouts, safe per-send `SmtpClient` lifecycle, and optional OAuth2/XOAUTH2 token hooks |

---

## Quick Start

### 1. Development & xUnit Testing (Zero Accidental Real Emails)

Works even in bare `new ServiceCollection()` tests without needing `AddLogging()`:

```csharp
using Microsoft.Extensions.DependencyInjection;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Models;

builder.Services
    .AddSnappyMailKit(o =>
    {
        o.DefaultFrom = new SnappyMailAddress("noreply@myapp.com", "MyApp");
    })
    .UseInMemoryCapture();
```

Send using the immutable fluent API (both `HtmlTemplate` and `TextTemplate` ship built in; `HtmlTemplate` HTML-encodes values to guard against markup injection):

```csharp
SnappyMailResult result = await mail
    .To("user@example.com", "Aarav")
    .Cc("ops@example.com")
    .ReplyTo("support@myapp.com")
    .Subject("Welcome!")
    .HtmlTemplate(
        "<h1>Hi {{Name}}</h1>",
        new Dictionary<string, string?> { ["Name"] = "Aarav" })
    .TextTemplate(
        "Hi {{Name}}",
        new Dictionary<string, string?> { ["Name"] = "Aarav" })
    .Header("X-Tenant-Id", "t_123")
    .Tag("onboarding")
    .Attach("invoice.pdf", pdfBytes, "application/pdf")
    .SendAsync(ct);

if (!result.IsSuccess)
{
    logger.LogWarning("Mail failed ({Kind}): {Message}", result.Error?.Kind, result.Error?.Message);
}
```

Or throw `SnappyMailSendException` on failure:

```csharp
await mail
    .To("user@example.com")
    .Subject("Your OTP")
    .Text("Your code is 482910")
    .SendOrThrowAsync(ct);
```

Assert sent emails in xUnit with no Docker or mocks:

```csharp
var capture = sp.GetRequiredService<ISnappyMailCapture>();
var sent = capture.FindByRecipient("user@example.com");

Assert.Single(sent);
Assert.Equal("Welcome!", capture.Last?.Message.Subject);
```

---

### 2. Production Setup with Automatic Failover & AI-Era Guardrails

Senders execute in **registration order**. If the primary provider returns a permanent failure or exhausts transient retries/timeouts, SnappyMailKit tries the next registered sender (caller `CancellationToken` aborts immediately without retrying or failing over):

```csharp
using SnappyMailKit.MailKit;
using SnappyMailKit.Models;

builder.Services
    .AddSnappyMailKit(o =>
    {
        o.DefaultFrom = new SnappyMailAddress("noreply@mycompany.com", "MyApp");
        o.Timeout = TimeSpan.FromSeconds(15);
        o.MaxAttachmentBytes = 25 * 1024 * 1024;
        o.Retry.MaxRetries = 2;

        // Staging / AI-agent sandbox: allow internal domains; redirect external recipients safely.
        // Leave RedirectAllTo null to block unauthorized recipients instead (SandboxBlocked).
        o.Sandbox.AllowedRecipientDomains.Add("mycompany.com");
        o.Sandbox.AllowedRecipientDomains.Add("*.staging.mycompany.com");
        o.Sandbox.RedirectAllTo = new SnappyMailAddress("qa-inbox@mycompany.com", "QA Sandbox");
    })
    .UseResend(o => o.ApiKey = builder.Configuration["Resend:ApiKey"]!)
    .UsePostmark(o =>
    {
        o.ServerToken = builder.Configuration["Postmark:ServerToken"]!;
        o.MessageStream = "outbound";
    })
    .UseMailKitSmtp(o =>
    {
        o.Host = "smtp.office365.com";
        o.Port = 587;
        o.Security = MailKitSmtpSecurity.StartTls;
        o.Username = builder.Configuration["Smtp:User"];
        o.Password = builder.Configuration["Smtp:Password"];
        // Optional OAuth2 / XOAUTH2 token hook:
        // o.OAuth2AccessTokenFactory = async ct => await tokenService.GetTokenAsync(ct);
    });
```

When the sandbox redirects a message, `To` is rewritten to `RedirectAllTo`, `Cc`/`Bcc` are cleared, and the original recipients are preserved in the `X-SnappyMail-Original-Recipients` header (configurable).

---

### 3. Inline Images (CID) & File Attachments

```csharp
var logo = await SnappyMailAttachment.FromFileAsync(
    "logo.png",
    contentId: "brand-logo",
    cancellationToken: ct);

await mail
    .To("user@example.com")
    .Subject("Monthly Report")
    .Html("""<img src="cid:brand-logo" alt="Logo" /><p>Report attached.</p>""")
    .Attach(logo)
    .Attach("report.csv", csvBytes, "text/csv")
    .SendAsync(ct);
```

---

## Configuration Reference

| Options Class | Key Properties | Default |
| :--- | :--- | :--- |
| **`SnappyMailOptions`** | `DefaultFrom`, `DefaultReplyTo`, `Timeout`, `MaxAttachmentBytes` | `Timeout = 15s`, `MaxAttachmentBytes = 25 MiB` |
| **`SnappyMailRetryOptions`** | `MaxRetries`, `BaseDelay`, `MaxDelay`, `UseJitter` | `2`, `250ms`, `5s`, `true` (equal jitter) |
| **`SnappyMailSandboxOptions`** | `AllowedRecipientDomains`, `RedirectAllTo`, `OriginalRecipientsHeaderName` | Disabled; header = `X-SnappyMail-Original-Recipients` |
| **`SnappyMailCaptureOptions`** | `MaxCapturedMessages`, `ProviderName` | `1000`, `"InMemoryCapture"` |
| **`ResendOptions`** | `ApiKey`, `BaseUrl`, `ProviderName` | `https://api.resend.com/`, `"Resend"` |
| **`PostmarkOptions`** | `ServerToken`, `MessageStream`, `BaseUrl`, `ProviderName` | `https://api.postmarkapp.com/`, `"outbound"`, `"Postmark"` |
| **`MailKitSmtpOptions`** | `Host`, `Port`, `Security`, `Username`, `Password`, `OAuth2AccessTokenFactory`, `SocketTimeout`, `CheckCertificateRevocation`, `LocalDomain`, `ProviderName` | Port `587`, `StartTlsWhenAvailable`, `SocketTimeout = 15s`, revocation check `true`, `"MailKitSmtp"` |

---

## OpenTelemetry & .NET Aspire Metrics

Subscribe to `SnappyMailDiagnostics.MeterName` (`"SnappyMailKit"`):

```csharp
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics.AddMeter(SnappyMailDiagnostics.MeterName));
```

| Instrument | Type | Tags | Description |
| :--- | :--- | :--- | :--- |
| `snappymailkit.emails.sent` | Counter | `provider`, `redirected` | Emails accepted for delivery |
| `snappymailkit.emails.failed` | Counter | `provider`, `error.kind` | Final failed sends |
| `snappymailkit.emails.retried` | Counter | `provider`, `error.kind` | Retry attempts scheduled |
| `snappymailkit.emails.blocked` | Counter | `reason` | Blocked by AI-era sandbox |
| `snappymailkit.emails.sandboxed` | Counter | `provider` | Redirected to `RedirectAllTo` |
| `snappymailkit.emails.failover` | Counter | `from.provider`, `to.provider` | Primary → fallback switches |
| `snappymailkit.send.duration` | Histogram (`ms`) | `provider`, `outcome` | End-to-end send duration |

---

## Extensibility & Ecosystem Roadmap

`SnappyMailKit` Core stays lightweight via **3 extension sockets** so new adapters can be added without breaking `v1.0.0` callers:

- **`ISnappyMailSender`** — register any transport (AWS SES, SendGrid, Brevo, Azure Communication Services, Microsoft Graph, `.eml` drop folder) via `.AddSender<TSender>()`.
- **`ISnappyMailTemplateRenderer`** — swap the built-in `{{Token}}` renderer for Razor, Liquid, or MJML via `.UseTemplateRenderer<TRenderer>()`.
- **`ISnappyMailInterceptor`** — hook `OnSendingAsync` / `OnSentAsync` via `.AddInterceptor<TInterceptor>()` for audit logging, PII redaction, per-tenant quotas, or background queuing.

### Open-Core Roadmap

- **Free & MIT:** `SnappyMailKit` Core, `SnappyMailKit.MailKit`, built-in Resend/Postmark HTTP senders, `InMemoryMailCapture`, AI-era domain allowlist/redirect sandbox, OpenTelemetry metrics, and planned community adapters (such as `SnappyMailKit.Razor`, `SnappyMailKit.SendGrid`, `SnappyMailKit.Ses`, and `SnappyMailKit.SnapLiteJob`).
- **Planned optional Pro add-ons (separate packages):** embedded ASP.NET Core visual dev inbox (`SnappyMailKit.DevInbox`), EF Core/SQL transactional outbox with dead-letter replay (`SnappyMailKit.Outbox`), enterprise AI PII/secret leak detection + quotas + weighted cost routing (`SnappyMailKit.GuardPro`), and dark-mode-ready responsive templates (`SnappyMailKit.Templates.Pro`).

---

## Verification & Architecture

- **Tests:** `100` passing test executions (`0` failed, `0` skipped) across `net8.0` and `net10.0`, including deterministic `FakeTimeProvider` retry/timeout tests and a loopback fake SMTP server.
- **Native AOT check:** `samples/SnappyMailKit.SampleApi` publishes cleanly with `PublishAot=true` and `JsonSerializerIsReflectionEnabledByDefault=false`.
- **Architecture Decision Records:** See [`docs/ARCHITECTURE_DECISIONS.md`](./docs/ARCHITECTURE_DECISIONS.md) for all 11 documented trade-offs (ADR-001 through ADR-011).

## License

MIT © [Manoj (`manojspro`)](./LICENSE) · More packages at [mprifact-hub.pages.dev](https://mprifact-hub.pages.dev)
