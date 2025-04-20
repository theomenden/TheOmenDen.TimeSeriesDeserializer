namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Models;

/// <summary>
/// Represents a single value in a time series.
/// </summary>
/// <remarks><seealso cref="System.IEquatable{T}" /></remarks>
public sealed record TimeSeriesItem<TValue>
    where TValue : notnull
{
    public DateTime Timestamp { get; init; }

    public Dictionary<int, TValue> Values { get; init; } = new();
}