using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using TheOmenDen.TimeSeriesDeserializer.Deserialization.Models;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Builders;

public interface ITimeSeriesBuilderOptions<T> where T : notnull
{
    ITimeSeriesBuilderOptions<T> WithContext(JsonTypeInfo<TimeSeriesItem<T>> typeInfo);
    ITimeSeriesBuilderOptions<T> WithOptions(JsonSerializerOptions options);
    ITimeSeriesBuilderOptions<T> WithLoggerFactory(ILoggerFactory factory);
    ITimeSeriesBuilderOptions<T> WithLogger(ILogger<TimeSeriesStreamDeserializer<T>> logger);
    ITimeSeriesBuilderOptions<T> WithJsonStreamFactory(Func<CancellationToken, Task<Stream>> factory);
    ITimeSeriesBuilderOptions<T> WithListPool(IListPool<TimeSeriesItem<T>> pool);
    ITimeSeriesBuilderOptions<T> WithBatchTuning(Func<int, TimeSpan, int> tuner);
    ITimeSeriesBuilderPipeline<T> Done();
}