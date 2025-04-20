namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Builders;

public interface ITimeSeriesBuilder<T> where T : notnull
{
    ITimeSeriesBuilderOptions<T> Create();
}