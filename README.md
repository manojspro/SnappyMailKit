# SnappyMailKit

Snappy, lightweight and Powerful Native AOT email kit for .NET - the modern FluentEmail alternative with 1-line DI, safe Dev/Test inbox capture, AI-agent recipient guardrails, retries, automatic provider failover, OpenTelemetry metrics, and pluggable MailKit 5 SMTP & zero-SDK HTTP senders.

[![NuGet: SnappyMailKit](https://img.shields.io/nuget/v/SnappyMailKit.svg?label=SnappyMailKit)](https://www.nuget.org/packages/SnappyMailKit)
[![NuGet: SnappyMailKit.MailKit](https://img.shields.io/nuget/v/SnappyMailKit.MailKit.svg?label=SnappyMailKit.MailKit)](https://www.nuget.org/packages/SnappyMailKit.MailKit)
[![CI](https://github.com/manojspro/SnappyMailKit/actions/workflows/ci.yml/badge.svg)](https://github.com/manojspro/SnappyMailKit/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](./LICENSE)

**Docs & Guides:** [https://mprifact-hub.pages.dev/nuget/snappy-mail-kit](https://mprifact-hub.pages.dev/nuget/snappy-mail-kit)

---

## Why SnappyMailKit?

MailKit is the gold standard for SMTP in .NET, yet sending a single transactional email usually means repeating ~25 lines of `MimeMessage`, `BodyBuilder`, connection handling, DI wiring, retries, and test mocks. Meanwhile, `FluentEmail` has not shipped a NuGet update since March 2022.

**SnappyMailKit** bridges that gap for **`.NET 8`** and **`.NET 10+`** with zero bloat:

- **Zero third-party dependencies in Core** - depends only on minimal `Microsoft.Extensions.*` abstractions.
- **Native AOT & trimming compatible** - `<IsAotCompatible>true</IsAotCompatible>`, source-generated `System.Text.Json` contexts, explicit `IValidateOptions<T>` validators, and zero runtime reflection.
- **Singleton-safe immutable fluent builder** - `ISnappyMail` spawns an immutable `ISnappyMailDraft` per chain, so concurrent requests and background workers don't mix recipients or subjects.
- **Non-throwing result receipts** - `SendAsync()` returns `SnappyMailResult` (`IsSuccess`, `MessageId`, `ProviderName`, `AttemptsMade`, `WasRedirected`, `WasBlocked`, `FailoverUsed`, `Duration`, `Error`), plus `.SendOrThrowAsync()` when you prefer exceptions.
- **Built-in Dev & xUnit inbox capture** - `InMemoryMailCapture` (`ISnappyMailCapture`) lets you assert recipients, subjects, bodies, headers, and attachments in milliseconds with no Docker or Mailpit setup.
- **AI-era safety guardrails** - `AllowedRecipientDomains` (exact or `*.subdomain`) and `RedirectAllTo` stop dev boxes, staging servers, and AI agents from accidentally emailing real customers.
- **Security defaults built in** - strips CR/LF/NUL control characters from subjects, display names, headers, tags, and attachment metadata, validates header names, enforces `MaxAttachmentBytes`, and HTML-encodes `HtmlTemplate` tokens by default.
- **Zero-SDK HTTP senders + MailKit 5 SMTP adapter** - Resend and Postmark ship right in Core via `IHttpClientFactory`; SMTP lives cleanly in `SnappyMailKit.MailKit` (`MailKit >= 5.1.0`, no BouncyCastle bloat).
- **Retries, timeouts & automatic failover** - exponential backoff with equal jitter, per-attempt timeouts distinguished from caller cancellation, and registration-order provider failover.
- **OpenTelemetry & .NET Aspire ready** - zero-allocation `[LoggerMessage]` logs and built-in `System.Diagnostics.Metrics` (`MeterName = "SnappyMailKit"`).
- **Deterministic testing** - injects `TimeProvider` everywhere so retries, timeouts, and capture timestamps run fast with `FakeTimeProvider`.

---

## Install

```bash
dotnet add package SnappyMailKit
