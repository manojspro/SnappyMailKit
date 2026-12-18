using Microsoft.Extensions.Options;
using SnappyMailKit.Abstractions;
using SnappyMailKit.Configuration;
using SnappyMailKit.Models;

namespace SnappyMailKit.Senders;

/// <summary>
/// Thread-safe, bounded in-memory email capture store and sender for local development and automated xUnit tests.
/// </summary>
public sealed class InMemoryMailCapture : ISnappyMailCapture, ISnappyMailSender
{
    private readonly object _gate = new();
    private readonly Queue<SnappyMailCapturedMessage> _messages = new();
    private readonly IOptions<SnappyMailCaptureOptions> _optionsAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of <see cref="InMemoryMailCapture"/>.
    /// </summary>
    /// <param name="optionsAccessor">Capture store configuration.</param>
    /// <param name="timeProvider">Time provider used for deterministic capture timestamps.</param>
    public InMemoryMailCapture(
        IOptions<SnappyMailCaptureOptions> optionsAccessor,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(optionsAccessor);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _optionsAccessor = optionsAccessor;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public string ProviderName => _optionsAccessor.Value.ProviderName;

    /// <inheritdoc />
    public IReadOnlyList<SnappyMailCapturedMessage> Sent
    {
        get
        {
            lock (_gate)
            {
                return [.. _messages];
            }
        }
    }

    /// <inheritdoc />
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _messages.Count;
            }
        }
    }

    /// <inheritdoc />
    public SnappyMailCapturedMessage? Last
    {
        get
        {
            lock (_gate)
            {
                SnappyMailCapturedMessage? last = null;
                foreach (SnappyMailCapturedMessage item in _messages)
                {
                    last = item;
                }

                return last;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SnappyMailCapturedMessage> FindByRecipient(string emailAddress)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(emailAddress);
        string target = emailAddress.Trim();

        lock (_gate)
        {
            List<SnappyMailCapturedMessage> matches = [];
            foreach (SnappyMailCapturedMessage captured in _messages)
            {
                foreach (SnappyMailAddress recipient in captured.Message.AllRecipients())
                {
                    if (string.Equals(recipient.Address, target, StringComparison.OrdinalIgnoreCase))
                    {
                        matches.Add(captured);
                        break;
                    }
                }
            }

            return matches;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SnappyMailCapturedMessage> FindBySubject(string subjectContains)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectContains);

        lock (_gate)
        {
            List<SnappyMailCapturedMessage> matches = [];
            foreach (SnappyMailCapturedMessage captured in _messages)
            {
                if (captured.Message.Subject.Contains(subjectContains, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(captured);
                }
            }

            return matches;
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        lock (_gate)
        {
            _messages.Clear();
        }
    }

    /// <inheritdoc />
    public ValueTask<SnappyMailSendAttemptResult> SendOnceAsync(
        SnappyMailMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        SnappyMailCaptureOptions options = _optionsAccessor.Value;
        string messageId = $"capture_{Guid.NewGuid():N}";
        SnappyMailCapturedMessage captured = new(
            messageId,
            message,
            _timeProvider.GetUtcNow(),
            options.ProviderName);

        lock (_gate)
        {
            int max = Math.Max(1, options.MaxCapturedMessages);
            while (_messages.Count >= max)
            {
                _messages.Dequeue();
            }

            _messages.Enqueue(captured);
        }

        return ValueTask.FromResult(SnappyMailSendAttemptResult.Succeeded(options.ProviderName, messageId));
    }
}
