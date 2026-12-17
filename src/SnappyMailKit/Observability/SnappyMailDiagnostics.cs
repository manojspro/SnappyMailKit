using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SnappyMailKit.Observability;

/// <summary>
/// Exposes OpenTelemetry and .NET Aspire metric instrumentation for SnappyMailKit.
/// Subscribe using <c>metrics.AddMeter(SnappyMailDiagnostics.MeterName)</c>.
/// </summary>
public static class SnappyMailDiagnostics
{
    /// <summary>
    /// The <see cref="Meter"/> name emitted by SnappyMailKit (<c>"SnappyMailKit"</c>).
    /// </summary>
    public const string MeterName = "SnappyMailKit";

    private static readonly Meter Meter = new(MeterName, "1.0.0");

    private static readonly Counter<long> EmailsSentCounter =
        Meter.CreateCounter<long>(
            name: "snappymailkit.emails.sent",
            unit: "{email}",
            description: "Total emails successfully accepted for delivery.");

    private static readonly Counter<long> EmailsFailedCounter =
        Meter.CreateCounter<long>(
            name: "snappymailkit.emails.failed",
            unit: "{email}",
            description: "Total emails that failed delivery.");

    private static readonly Counter<long> EmailsRetriedCounter =
        Meter.CreateCounter<long>(
            name: "snappymailkit.emails.retried",
            unit: "{attempt}",
            description: "Total retry attempts scheduled after transient failures or timeouts.");

    private static readonly Counter<long> EmailsBlockedCounter =
        Meter.CreateCounter<long>(
            name: "snappymailkit.emails.blocked",
            unit: "{email}",
            description: "Total emails blocked by the AI-era recipient safety sandbox.");

    private static readonly Counter<long> EmailsSandboxedCounter =
        Meter.CreateCounter<long>(
            name: "snappymailkit.emails.sandboxed",
            unit: "{email}",
            description: "Total emails redirected to a safe test inbox by the sandbox.");

    private static readonly Counter<long> EmailsFailoverCounter =
        Meter.CreateCounter<long>(
            name: "snappymailkit.emails.failover",
            unit: "{switch}",
            description: "Total automatic failover switches from one provider to the next.");

    private static readonly Histogram<double> SendDurationHistogram =
        Meter.CreateHistogram<double>(
            name: "snappymailkit.send.duration",
            unit: "ms",
            description: "End-to-end email send pipeline duration in milliseconds.");

    internal static void RecordSent(string provider, bool wasRedirected, TimeSpan duration)
    {
        TagList tags = new()
        {
            { "provider", provider },
            { "redirected", wasRedirected }
        };
        EmailsSentCounter.Add(1, tags);
        RecordDuration(provider, "sent", duration);
    }

    internal static void RecordFailed(string provider, string errorKind, TimeSpan duration)
    {
        TagList tags = new()
        {
            { "provider", provider },
            { "error.kind", errorKind }
        };
        EmailsFailedCounter.Add(1, tags);
        RecordDuration(provider, "failed", duration);
    }

    internal static void RecordRetried(string provider, string errorKind)
    {
        TagList tags = new()
        {
            { "provider", provider },
            { "error.kind", errorKind }
        };
        EmailsRetriedCounter.Add(1, tags);
    }

    internal static void RecordBlocked(string reason, TimeSpan duration)
    {
        TagList tags = new()
        {
            { "reason", reason }
        };
        EmailsBlockedCounter.Add(1, tags);
        RecordDuration("Sandbox", "blocked", duration);
    }

    internal static void RecordSandboxed(string provider)
    {
        TagList tags = new()
        {
            { "provider", provider }
        };
        EmailsSandboxedCounter.Add(1, tags);
    }

    internal static void RecordFailover(string fromProvider, string toProvider)
    {
        TagList tags = new()
        {
            { "from.provider", fromProvider },
            { "to.provider", toProvider }
        };
        EmailsFailoverCounter.Add(1, tags);
    }

    private static void RecordDuration(string provider, string outcome, TimeSpan duration)
    {
        TagList tags = new()
        {
            { "provider", provider },
            { "outcome", outcome }
        };
        SendDurationHistogram.Record(duration.TotalMilliseconds, tags);
    }
}
