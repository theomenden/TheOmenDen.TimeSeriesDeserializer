namespace TheOmenDen.TimeSeriesDeserializer.Deserialization;

public static class BatchTuningStrategies
{
    private const double AdjustmentSmoothing = 0.2;
    private const int DefaultBatchSize = 64;

    public static Func<int, TimeSpan, int> DefaultAdaptiveStrategy(int min = 16, int max = 256)
        => (count, elapsed) =>
        {
            double ms = elapsed.TotalMilliseconds;
            if (count is 0) return min;

            var target = DefaultBatchSize;

            if (elapsed.TotalMilliseconds < 0.5) target = DefaultBatchSize * 2;
            if (elapsed.TotalMilliseconds > 5) target = DefaultBatchSize / 2;

            return (int)Math.Clamp(
                (DefaultBatchSize * (1 - AdjustmentSmoothing)) + (target * AdjustmentSmoothing),
                min, max);
        };
}