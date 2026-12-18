using SnappyMailKit.Configuration;

namespace SnappyMailKit.Pipeline;

internal static class RetryPolicy
{
    internal static TimeSpan ComputeDelay(
        int retryIndex,
        SnappyMailRetryOptions options,
        Func<double>? jitterSampleProvider = null)
    {
        if (options.BaseDelay <= TimeSpan.Zero || options.MaxDelay <= TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        double multiplier = Math.Pow(2.0, Math.Clamp(retryIndex, 0, 30));
        double rawMs = options.BaseDelay.TotalMilliseconds * multiplier;
        double cappedMs = Math.Min(rawMs, options.MaxDelay.TotalMilliseconds);

        if (!options.UseJitter)
        {
            return TimeSpan.FromMilliseconds(cappedMs);
        }

        double sample = jitterSampleProvider is not null
            ? Math.Clamp(jitterSampleProvider(), 0.0, 1.0)
            : Random.Shared.NextDouble();

        // Equal jitter: [capped/2, capped]
        double half = cappedMs / 2.0;
        return TimeSpan.FromMilliseconds(half + (sample * half));
    }
}
