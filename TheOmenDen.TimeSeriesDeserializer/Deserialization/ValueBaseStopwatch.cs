namespace TheOmenDen.TimeSeriesDeserializer.Deserialization;

internal readonly struct ValueBaseStopwatch
{
    private static readonly double TimestampToticks = TimeSpan.TicksPerSecond / (double)System.Diagnostics.Stopwatch.Frequency;
    private readonly long _startTimestamp;
    private ValueBaseStopwatch(long start) => _startTimestamp = start;

    public static ValueBaseStopwatch StartNew() => new(System.Diagnostics.Stopwatch.GetTimestamp());

    public TimeSpan GetElapsedTime() => TimeSpan.FromTicks((long)((System.Diagnostics.Stopwatch.GetTimestamp() - _startTimestamp) * TimestampToticks));
}