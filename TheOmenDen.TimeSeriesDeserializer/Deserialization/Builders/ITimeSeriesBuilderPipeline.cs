using TheOmenDen.TimeSeriesDeserializer.Deserialization.Models;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Builders;

public interface ITimeSeriesBuilderPipeline<T> where T : notnull
{
    ITimeSeriesBuilderPipeline<T> WithValidator(Func<TimeSeriesItem<T>, bool> validator);
    ITimeSeriesBuilderPipeline<T> WithFilter(Func<TimeSeriesItem<T>, bool> predicate);
    Task<IAsyncEnumerable<TimeSeriesItem<T>>> BuildAsync(CancellationToken cancellationToken = default);

}