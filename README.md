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
