using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Configuration;
using SnappyMailKit.Models;
using SnappyMailKit.Pipeline;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class RetryTimeoutAndFailoverTests
{
    private static SnappyMailMessage CreateValidMessage()
    {
        return new SnappyMailMessage(
            from: new SnappyMailAddress("noreply@myapp.com"),
            to: [new SnappyMailAddress("user@example.com")],
            subject: "Alert",
            textBody: "Hi");
    }

    [Fact]
    public void RetryPolicy_ComputesExponentialBackoffAndEqualJitterBounds()
    {
        SnappyMailRetryOptions noJitter = new()
        {
            BaseDelay = TimeSpan.FromMilliseconds(100),
            MaxDelay = TimeSpan.FromMilliseconds(350),
            UseJitter = false
        };

        Assert.Equal(TimeSpan.FromMilliseconds(100), RetryPolicy.ComputeDelay(0, noJitter));
        Assert.Equal(TimeSpan.FromMilliseconds(200), RetryPolicy.ComputeDelay(1, noJitter));
        Assert.Equal(TimeSpan.FromMilliseconds(350), RetryPolicy.ComputeDelay(2, noJitter));

        SnappyMailRetryOptions withJitter = new()
        {
            BaseDelay = TimeSpan.FromMilliseconds(200),
            MaxDelay = TimeSpan.FromSeconds(5),
            UseJitter = true
        };

        Assert.Equal(TimeSpan.FromMilliseconds(100), RetryPolicy.ComputeDelay(0, withJitter, static () => 0.0));
        Assert.Equal(TimeSpan.FromMilliseconds(150), RetryPolicy.ComputeDelay(0, withJitter, static () => 0.5));
        Assert.Equal(TimeSpan.FromMilliseconds(200), RetryPolicy.ComputeDelay(0, withJitter, static () => 1.0));
        Assert.Equal(TimeSpan.Zero, RetryPolicy.ComputeDelay(0, new SnappyMailRetryOptions { BaseDelay = TimeSpan.Zero }));
    }

    [Fact]
    public async Task Dispatcher_RetriesTransientFailureUsingDeterministicFakeTimeProvider()
    {
        FakeTimeProvider fakeTime = new();
        SnappyMailOptions options = new();
        options.Retry.MaxRetries = 2;
        options.Retry.BaseDelay = TimeSpan.FromSeconds(1);
        options.Retry.MaxDelay = TimeSpan.FromSeconds(10);
        options.Retry.UseJitter = false;

        int calls = 0;
        ScriptedSender sender = new("Primary", (_, _) =>
        {
            calls++;
            return calls < 3
                ? ValueTask.FromResult(SnappyMailSendAttemptResult.Failed("Primary", new SnappyMailError(SnappyMailErrorKind.TransientFailure, "503")))
                : ValueTask.FromResult(SnappyMailSendAttemptResult.Succeeded("Primary", "msg_ok"));
        });

        SnappyMailDispatcher dispatcher = new(Options.Create(options), [sender], [], fakeTime, null, static () => 1.0);

        Task<SnappyMailResult> sendTask = dispatcher.DispatchAsync(CreateValidMessage(), CancellationToken.None).AsTask();

        // Attempt 1 failed synchronously and is now waiting 1s backoff
        Assert.Equal(1, calls);
        Assert.False(sendTask.IsCompleted);

        fakeTime.Advance(TimeSpan.FromMilliseconds(999));
        await Task.Yield();
        Assert.Equal(1, calls);

        fakeTime.Advance(TimeSpan.FromMilliseconds(1));
        await Task.Yield();
        Assert.Equal(2, calls);
        Assert.False(sendTask.IsCompleted);

        // Attempt 2 waits 2s backoff
        fakeTime.Advance(TimeSpan.FromSeconds(2));
        SnappyMailResult result = await sendTask;

        Assert.True(result.IsSuccess);
        Assert.Equal("msg_ok", result.MessageId);
        Assert.Equal(3, result.AttemptsMade);
        Assert.False(result.FailoverUsed);
    }

    [Fact]
    public async Task Dispatcher_SkipsRemainingRetriesOnPermanentFailureAndFailsOverToSecondary()
    {
        FakeTimeProvider fakeTime = new();
        SnappyMailOptions options = new();
        options.Retry.MaxRetries = 3;

        ScriptedSender primary = new("Resend", (_, _) =>
            ValueTask.FromResult(SnappyMailSendAttemptResult.Failed("Resend", new SnappyMailError(SnappyMailErrorKind.PermanentFailure, "422 rejected"))));
        ScriptedSender fallback = new("Postmark", (_, _) =>
            ValueTask.FromResult(SnappyMailSendAttemptResult.Succeeded("Postmark", "pm_123")));

        SnappyMailDispatcher dispatcher = new(Options.Create(options), [primary, fallback], [], fakeTime);
        SnappyMailResult result = await dispatcher.DispatchAsync(CreateValidMessage(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Postmark", result.ProviderName);
        Assert.Equal("pm_123", result.MessageId);
        Assert.True(result.FailoverUsed);
        Assert.Equal(1, primary.CallCount);
        Assert.Equal(1, fallback.CallCount);
        Assert.Equal(2, result.AttemptsMade);
    }

    [Fact]
    public async Task Dispatcher_DistinguishesPerAttemptTimeoutFromCallerCancellation()
    {
        FakeTimeProvider fakeTime = new();
        SnappyMailOptions options = new() { Timeout = TimeSpan.FromSeconds(5) };
        options.Retry.MaxRetries = 0;

        TaskCompletionSource attemptStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ScriptedSender hangingSender = new("SlowSmtp", async (_, ct) =>
        {
            attemptStarted.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return SnappyMailSendAttemptResult.Succeeded("SlowSmtp");
        });

        SnappyMailDispatcher dispatcher = new(Options.Create(options), [hangingSender], [], fakeTime);

        Task<SnappyMailResult> timeoutTask = dispatcher.DispatchAsync(CreateValidMessage(), CancellationToken.None).AsTask();
        await attemptStarted.Task;
        fakeTime.Advance(TimeSpan.FromSeconds(5));
        SnappyMailResult timeoutResult = await timeoutTask;

        Assert.False(timeoutResult.IsSuccess);
        Assert.Equal(SnappyMailErrorKind.Timeout, timeoutResult.Error?.Kind);

        using CancellationTokenSource callerCts = new();
        ScriptedSender cancelFallback = new("ShouldNotRun", (_, _) => ValueTask.FromResult(SnappyMailSendAttemptResult.Succeeded("ShouldNotRun")));
        SnappyMailDispatcher cancelDispatcher = new(Options.Create(options), [hangingSender, cancelFallback], [], fakeTime);

        attemptStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<SnappyMailResult> cancelTask = cancelDispatcher.DispatchAsync(CreateValidMessage(), callerCts.Token).AsTask();
        await attemptStarted.Task;
        await callerCts.CancelAsync();
        SnappyMailResult cancelledResult = await cancelTask;

        Assert.False(cancelledResult.IsSuccess);
        Assert.Equal(SnappyMailErrorKind.Cancelled, cancelledResult.Error?.Kind);
        Assert.Equal(0, cancelFallback.CallCount);
    }

    [Fact]
    public async Task Dispatcher_HandlesNoSenderAndUnexpectedExceptionsGracefully()
    {
        FakeTimeProvider fakeTime = new();
        SnappyMailOptions options = new();
        options.Retry.MaxRetries = 0;

        SnappyMailDispatcher noSender = new(Options.Create(options), [], [], fakeTime);
        SnappyMailResult noSenderResult = await noSender.DispatchAsync(CreateValidMessage(), CancellationToken.None);
        Assert.False(noSenderResult.IsSuccess);
        Assert.Equal(SnappyMailErrorKind.NoSenderConfigured, noSenderResult.Error?.Kind);

        ScriptedSender throwing = new("Boom", (_, _) => throw new InvalidOperationException("socket exploded"));
        SnappyMailDispatcher throwingDispatcher = new(Options.Create(options), [throwing], [], fakeTime);
        SnappyMailResult thrownResult = await throwingDispatcher.DispatchAsync(CreateValidMessage(), CancellationToken.None);

        Assert.False(thrownResult.IsSuccess);
        Assert.Equal(SnappyMailErrorKind.TransientFailure, thrownResult.Error?.Kind);
        Assert.Contains("socket exploded", thrownResult.Error?.Message, StringComparison.Ordinal);
    }

    private sealed class ScriptedSender(
        string providerName,
        Func<SnappyMailMessage, CancellationToken, ValueTask<SnappyMailSendAttemptResult>> handler) : ISnappyMailSender
    {
        public string ProviderName { get; } = providerName;
        public int CallCount { get; private set; }

        public ValueTask<SnappyMailSendAttemptResult> SendOnceAsync(
            SnappyMailMessage message,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return handler(message, cancellationToken);
        }
    }
}
