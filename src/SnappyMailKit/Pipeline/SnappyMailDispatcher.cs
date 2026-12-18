using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Configuration;
using SnappyMailKit.Models;
using SnappyMailKit.Observability;

namespace SnappyMailKit.Pipeline;

internal sealed class SnappyMailDispatcher
{
    private readonly IOptions<SnappyMailOptions> _optionsAccessor;
    private readonly IReadOnlyList<ISnappyMailSender> _senders;
    private readonly IReadOnlyList<ISnappyMailInterceptor> _interceptors;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SnappyMailDispatcher> _logger;
    private readonly Func<double>? _jitterSampleProvider;

    public SnappyMailDispatcher(
        IOptions<SnappyMailOptions> optionsAccessor,
        IEnumerable<ISnappyMailSender> senders,
        IEnumerable<ISnappyMailInterceptor> interceptors,
        TimeProvider timeProvider,
        ILogger<SnappyMailDispatcher>? logger = null)
        : this(optionsAccessor, senders, interceptors, timeProvider, logger, jitterSampleProvider: null)
    {
    }

    internal SnappyMailDispatcher(
        IOptions<SnappyMailOptions> optionsAccessor,
        IEnumerable<ISnappyMailSender> senders,
        IEnumerable<ISnappyMailInterceptor> interceptors,
        TimeProvider timeProvider,
        ILogger<SnappyMailDispatcher>? logger,
        Func<double>? jitterSampleProvider)
    {
        _optionsAccessor = optionsAccessor;
        _senders = [.. senders];
        _interceptors = [.. interceptors];
        _timeProvider = timeProvider;
        _logger = logger ?? NullLogger<SnappyMailDispatcher>.Instance;
        _jitterSampleProvider = jitterSampleProvider;
    }

    public async ValueTask<SnappyMailResult> DispatchAsync(
        SnappyMailMessage rawMessage,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rawMessage);

        long startTimestamp = _timeProvider.GetTimestamp();
        SnappyMailOptions options = _optionsAccessor.Value;

        // 1. Sanitize control characters (CR/LF/NUL) and apply global defaults
        SnappyMailMessage sanitized = HeaderSanitizer.SanitizeAndApplyDefaults(rawMessage, options);

        // 2. Local validation before any network/transport call
        SnappyMailError? validationError = MessageValidator.Validate(sanitized, options);
        if (validationError is not null)
        {
            TimeSpan elapsed = _timeProvider.GetElapsedTime(startTimestamp);
            SnappyMailDiagnostics.RecordFailed("Validation", validationError.Kind.ToString(), elapsed);
            SnappyMailLog.EmailFailed(_logger, "Validation", 0, validationError.Kind, validationError.Message, null);
            SnappyMailResult failedResult = SnappyMailResult.Failed("Validation", validationError, 0, false, false, false, elapsed);
            await NotifyInterceptorsSentAsync(sanitized, failedResult, cancellationToken).ConfigureAwait(false);
            return failedResult;
        }

        // 3. AI-era recipient safety sandbox
        SandboxDecision sandboxDecision = SandboxGuardrail.Evaluate(sanitized, options.Sandbox);
        if (sandboxDecision.IsBlocked)
        {
            TimeSpan elapsed = _timeProvider.GetElapsedTime(startTimestamp);
            string reason = sandboxDecision.BlockReason ?? "Recipient blocked by sandbox policy.";
            SnappyMailDiagnostics.RecordBlocked("domain_not_allowed", elapsed);
            SnappyMailLog.EmailBlockedBySandbox(_logger, reason);

            SnappyMailError blockError = new(SnappyMailErrorKind.SandboxBlocked, reason, "SANDBOX_BLOCKED");
            SnappyMailResult blockedResult = SnappyMailResult.Failed("Sandbox", blockError, 0, false, true, false, elapsed);
            await NotifyInterceptorsSentAsync(sanitized, blockedResult, cancellationToken).ConfigureAwait(false);
            return blockedResult;
        }

        SnappyMailMessage currentMessage = sandboxDecision.Message;
        bool wasRedirected = sandboxDecision.WasRedirected;
        if (wasRedirected && options.Sandbox.RedirectAllTo is not null)
        {
            SnappyMailLog.EmailRedirectedBySandbox(_logger, options.Sandbox.RedirectAllTo.Address, sandboxDecision.OriginalRecipientCount);
        }

        // 4. Pre-send interceptors
        foreach (ISnappyMailInterceptor interceptor in _interceptors)
        {
            currentMessage = await interceptor.OnSendingAsync(currentMessage, cancellationToken).ConfigureAwait(false);
        }

        // 5. Ensure at least one sender is registered
        if (_senders.Count == 0)
        {
            TimeSpan elapsed = _timeProvider.GetElapsedTime(startTimestamp);
            SnappyMailError noSenderError = new(
                SnappyMailErrorKind.NoSenderConfigured,
                "No ISnappyMailSender is registered. Call .UseInMemoryCapture(), .UseResend(...), .UsePostmark(...), .UseMailKitSmtp(...), or .AddSender<T>().",
                "NO_SENDER");
            SnappyMailDiagnostics.RecordFailed("None", noSenderError.Kind.ToString(), elapsed);
            SnappyMailLog.EmailFailed(_logger, "None", 0, noSenderError.Kind, noSenderError.Message, null);
            SnappyMailResult noSenderResult = SnappyMailResult.Failed("None", noSenderError, 0, wasRedirected, false, false, elapsed);
            await NotifyInterceptorsSentAsync(currentMessage, noSenderResult, cancellationToken).ConfigureAwait(false);
            return noSenderResult;
        }

        // 6. Ordered failover + retry + per-attempt timeout loop
        TimeSpan attemptTimeout = currentMessage.TimeoutOverride ?? options.Timeout;
        int maxRetries = Math.Max(0, options.Retry.MaxRetries);
        int totalAttempts = 0;
        string lastProvider = _senders[0].ProviderName;
        SnappyMailError? lastError = null;

        for (int senderIndex = 0; senderIndex < _senders.Count; senderIndex++)
        {
            ISnappyMailSender sender = _senders[senderIndex];
            lastProvider = sender.ProviderName;
            bool failoverUsed = senderIndex > 0;

            for (int retryAttempt = 0; retryAttempt <= maxRetries; retryAttempt++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return await CompleteCancelledAsync(currentMessage, sender.ProviderName, totalAttempts, wasRedirected, failoverUsed, startTimestamp).ConfigureAwait(false);
                }

                totalAttempts++;
                SnappyMailSendAttemptResult attempt = await ExecuteSingleAttemptAsync(sender, currentMessage, attemptTimeout, cancellationToken).ConfigureAwait(false);

                if (attempt.IsSuccess)
                {
                    TimeSpan elapsed = _timeProvider.GetElapsedTime(startTimestamp);
                    if (wasRedirected)
                    {
                        SnappyMailDiagnostics.RecordSandboxed(sender.ProviderName);
                    }

                    SnappyMailDiagnostics.RecordSent(sender.ProviderName, wasRedirected, elapsed);
                    SnappyMailLog.EmailSent(_logger, sender.ProviderName, attempt.MessageId, totalAttempts, wasRedirected, elapsed.TotalMilliseconds);

                    SnappyMailResult successResult = SnappyMailResult.Succeeded(
                        sender.ProviderName,
                        attempt.MessageId,
                        totalAttempts,
                        wasRedirected,
                        failoverUsed,
                        elapsed);

                    await NotifyInterceptorsSentAsync(currentMessage, successResult, cancellationToken).ConfigureAwait(false);
                    return successResult;
                }

                lastError = attempt.Error ?? new SnappyMailError(SnappyMailErrorKind.TransientFailure, "Unknown transport failure.");

                if (lastError.Kind == SnappyMailErrorKind.Cancelled)
                {
                    return await CompleteCancelledAsync(currentMessage, sender.ProviderName, totalAttempts, wasRedirected, failoverUsed, startTimestamp).ConfigureAwait(false);
                }

                bool canRetry = lastError.IsRetryable && retryAttempt < maxRetries;
                if (canRetry)
                {
                    TimeSpan delay = RetryPolicy.ComputeDelay(retryAttempt, options.Retry, _jitterSampleProvider);
                    SnappyMailDiagnostics.RecordRetried(sender.ProviderName, lastError.Kind.ToString());
                    SnappyMailLog.RetryingAttempt(_logger, retryAttempt + 1, sender.ProviderName, lastError.Kind, lastError.Message, delay.TotalMilliseconds);

                    if (delay > TimeSpan.Zero)
                    {
                        try
                        {
                            await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                        {
                            return await CompleteCancelledAsync(currentMessage, sender.ProviderName, totalAttempts, wasRedirected, failoverUsed, startTimestamp).ConfigureAwait(false);
                        }
                    }

                    continue;
                }

                // Permanent failure or retries exhausted on this sender -> exit retry loop to try fallback sender
                break;
            }

            if (senderIndex + 1 < _senders.Count && lastError is not null)
            {
                string nextProvider = _senders[senderIndex + 1].ProviderName;
                SnappyMailDiagnostics.RecordFailover(sender.ProviderName, nextProvider);
                SnappyMailLog.FailingOver(_logger, sender.ProviderName, lastError.Kind, nextProvider);
            }
        }

        // 7. All senders exhausted
        TimeSpan totalElapsed = _timeProvider.GetElapsedTime(startTimestamp);
        SnappyMailError finalError = lastError ?? new SnappyMailError(SnappyMailErrorKind.TransientFailure, "All configured email providers failed.");
        SnappyMailDiagnostics.RecordFailed(lastProvider, finalError.Kind.ToString(), totalElapsed);
        SnappyMailLog.EmailFailed(_logger, lastProvider, totalAttempts, finalError.Kind, finalError.Message, finalError.Exception);

        SnappyMailResult finalFailed = SnappyMailResult.Failed(
            lastProvider,
            finalError,
            totalAttempts,
            wasRedirected,
            wasBlocked: false,
            failoverUsed: _senders.Count > 1,
            duration: totalElapsed);

        await NotifyInterceptorsSentAsync(currentMessage, finalFailed, cancellationToken).ConfigureAwait(false);
        return finalFailed;
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Dispatcher returns non-throwing SnappyMailResult receipts and classifies unexpected provider exceptions.")]
    private async ValueTask<SnappyMailSendAttemptResult> ExecuteSingleAttemptAsync(
        ISnappyMailSender sender,
        SnappyMailMessage message,
        TimeSpan attemptTimeout,
        CancellationToken callerToken)
    {
        using CancellationTokenSource timeoutCts = new(attemptTimeout, _timeProvider);
        using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(callerToken, timeoutCts.Token);

        try
        {
            return await sender.SendOnceAsync(message, linkedCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (callerToken.IsCancellationRequested)
        {
            return SnappyMailSendAttemptResult.Failed(
                sender.ProviderName,
                new SnappyMailError(SnappyMailErrorKind.Cancelled, "Email send was cancelled by the caller.", "CALLER_CANCELLED", exception: ex));
        }
        catch (OperationCanceledException ex) when (timeoutCts.IsCancellationRequested)
        {
            return SnappyMailSendAttemptResult.Failed(
                sender.ProviderName,
                new SnappyMailError(
                    SnappyMailErrorKind.Timeout,
                    $"Provider '{sender.ProviderName}' timed out after {attemptTimeout.TotalMilliseconds:F0} ms.",
                    "TIMEOUT",
                    exception: ex));
        }
        catch (Exception ex)
        {
            return SnappyMailSendAttemptResult.Failed(
                sender.ProviderName,
                new SnappyMailError(
                    SnappyMailErrorKind.TransientFailure,
                    $"Provider '{sender.ProviderName}' threw an unexpected exception: {ex.Message}",
                    "UNEXPECTED_EXCEPTION",
                    exception: ex));
        }
    }

    private async ValueTask<SnappyMailResult> CompleteCancelledAsync(
        SnappyMailMessage message,
        string providerName,
        int attemptsMade,
        bool wasRedirected,
        bool failoverUsed,
        long startTimestamp)
    {
        TimeSpan elapsed = _timeProvider.GetElapsedTime(startTimestamp);
        SnappyMailError cancelledError = new(SnappyMailErrorKind.Cancelled, "Email send was cancelled by the caller.", "CALLER_CANCELLED");
        SnappyMailDiagnostics.RecordFailed(providerName, cancelledError.Kind.ToString(), elapsed);
        SnappyMailLog.EmailFailed(_logger, providerName, attemptsMade, cancelledError.Kind, cancelledError.Message, null);
        SnappyMailResult result = SnappyMailResult.Failed(providerName, cancelledError, attemptsMade, wasRedirected, false, failoverUsed, elapsed);
        await NotifyInterceptorsSentAsync(message, result, CancellationToken.None).ConfigureAwait(false);
        return result;
    }

    private async ValueTask NotifyInterceptorsSentAsync(
        SnappyMailMessage message,
        SnappyMailResult result,
        CancellationToken cancellationToken)
    {
        foreach (ISnappyMailInterceptor interceptor in _interceptors)
        {
            await interceptor.OnSentAsync(message, result, cancellationToken).ConfigureAwait(false);
        }
    }
}
