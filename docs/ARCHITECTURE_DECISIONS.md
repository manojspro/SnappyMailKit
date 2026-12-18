
#### 4. `docs/ARCHITECTURE_DECISIONS.md`
Save this into `docs/ARCHITECTURE_DECISIONS.md`:

```markdown
# Architecture Decisions — SnappyMailKit

This document records the core design choices and trade-offs in `SnappyMailKit` and `SnappyMailKit.MailKit` (`v1.0.0`).

## ADR-001: Separate Zero-Dependency Core from `SnappyMailKit.MailKit`
- **Decision:** Keep `SnappyMailKit` Core dependent only on minimal `Microsoft.Extensions.*` abstractions (with zero third-party packages). Place MailKit 5.1+ SMTP support in the companion `SnappyMailKit.MailKit` package.
- **Why:** Teams sending solely over HTTP (Resend/Postmark) or testing with `InMemoryMailCapture` avoid pulling SMTP/MIME assemblies into their binaries, while SMTP users get MailKit 5.x (without legacy BouncyCastle dependencies) via a single extra line.
- **Trade-off:** SMTP users install two packages (`SnappyMailKit` + `SnappyMailKit.MailKit`) instead of one.

## ADR-002: Immutable Fluent Drafts (`ISnappyMail` → `ISnappyMailDraft`)
- **Decision:** Register `ISnappyMail` as a singleton factory; each fluent method call (`.To(...)`, `.Subject(...)`, `.Attach(...)`) returns a new `SnappyMailDraft` snapshot.
- **Why:** Mutable fluent builders (like `IFluentEmail`) risk cross-request state leaks if accidentally captured in a singleton service or background worker. Immutable drafts are thread-safe by construction.
- **Trade-off:** Slight per-chain list/dictionary copy allocations—negligible compared to network or SMTP I/O.

## ADR-003: Consistent `SnappyMail*` Public Type Prefix
- **Decision:** Prefix public models, interfaces, exceptions, and core options with `SnappyMail*` (for example `SnappyMailMessage`, `SnappyMailResult`, `SnappyMailOptions`). Adapter types inside `SnappyMailKit.MailKit` avoid stuttering names (`MailKitSmtpOptions`, `MailKitSmtpSender`, `MailKitSmtpSecurity`).
- **Why:** Prevents collisions with `System.Net.Mail` types and groups the entire public API predictably in IDE IntelliSense.

## ADR-004: Non-Throwing `SnappyMailResult` with Optional `SendOrThrowAsync`
- **Decision:** `SendAsync()` returns a structured `SnappyMailResult` receipt (including `SnappyMailErrorKind`) rather than throwing for validation, sandbox blocks, timeouts, or provider outages. Callers wanting exception flow can call `SendOrThrowAsync()`.
- **Why:** Email delivery regularly experiences transient network failures and sandbox blocks. Explicit results simplify control flow and avoid expensive exception-driven branching.
- **Trade-off:** Callers must inspect `result.IsSuccess` when using `SendAsync()`.

## ADR-005: Centralized Dispatcher Pipeline (Single-Attempt Senders)
- **Decision:** `ISnappyMailSender.SendOnceAsync(...)` performs exactly one delivery attempt and classifies failures (`TransientFailure`, `PermanentFailure`, `ProviderMisconfigured`). Validation, sanitization, sandboxing, interceptors, retries, timeouts, failover, logging, and OpenTelemetry metrics live centrally in `SnappyMailDispatcher`.
- **Why:** Guarantees consistent behavior across Resend, Postmark, MailKit SMTP, `InMemoryMailCapture`, and custom user senders without duplicating complex retry or metric code.

## ADR-006: AI-Era Sandbox Guardrails & Header Sanitization
- **Decision:** Sanitize CR/LF/NUL control characters across subjects, display names, headers, tags, and attachment metadata before validation. Enforce `AllowedRecipientDomains` (exact or `*.subdomain`) and optional `RedirectAllTo` (preserving original recipients in `X-SnappyMail-Original-Recipients`) prior to invoking any transport.
- **Why:** Staging apps and autonomous AI agents can inadvertently target real customer addresses. Central sandboxing blocks or diverts unauthorized recipients before any network call leaves the host.

## ADR-007: Native AOT & Zero Runtime Reflection
- **Decision:** Enable `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>` across both libraries, use source-generated `System.Text.Json` (`SnappyMailJsonContext`) for HTTP providers, validate options with explicit `IValidateOptions<T>` implementations, and annotate generic DI helpers with `[DynamicallyAccessedMembers(PublicConstructors)]`.
- **Why:** Ensures clean trimming and Native AOT publishing (verified by `samples/SnappyMailKit.SampleApi` with `JsonSerializerIsReflectionEnabledByDefault=false`).

## ADR-008: Deterministic Timing via `TimeProvider`
- **Decision:** Inject `TimeProvider` into retry delays, per-attempt timeout `CancellationTokenSource` instances, duration measurements, and `InMemoryMailCapture` timestamps.
- **Why:** Allows unit tests to simulate multi-second backoffs and timeouts deterministically in milliseconds using `FakeTimeProvider` without flaky `Thread.Sleep` waits.

## ADR-009: Future-Proof Extension Sockets
- **Decision:** Ship `ISnappyMailSender`, `ISnappyMailTemplateRenderer`, and `ISnappyMailInterceptor` in `v1.0.0`, along with a built-in zero-reflection `SimpleTokenTemplateRenderer` that HTML-encodes values by default.
- **Why:** Supports future companion packages (Razor/Liquid templating, background job bridges, audit/outbox interceptors, additional HTTP providers) without breaking `v1.0.0` contracts or bloating Core.

## ADR-010: Optional `ILogger` Constructor Fallback
- **Decision:** Accept `ILogger<SnappyMailDispatcher>? logger = null` and fall back to `NullLogger<SnappyMailDispatcher>.Instance` instead of registering a global `NullLogger<>` in `IServiceCollection`.
- **Why:** Enables 1-line `new ServiceCollection().AddSnappyMailKit().UseInMemoryCapture()` usage in bare console apps and xUnit tests without risking silencing real logging in ASP.NET Core apps regardless of registration order.

## ADR-011: Fresh `SmtpClient` Lifecycle per Send in `MailKitSmtpSender`
- **Decision:** Create, connect, authenticate, send, cleanly disconnect, and dispose a `MailKit.Net.Smtp.SmtpClient` per `SendOnceAsync` call, while exposing `ISmtpClient`-backed internal construction for testing.
- **Why:** `SmtpClient` is not thread-safe for concurrent sends, and stale pooled sockets break silently behind firewalls/proxies. Per-send isolation avoids concurrency bugs for transactional email workloads.
- **Trade-off:** Higher handshake overhead than pooled connections for very high-volume bulk SMTP blasts (where HTTP APIs or dedicated relays are typically preferred).
