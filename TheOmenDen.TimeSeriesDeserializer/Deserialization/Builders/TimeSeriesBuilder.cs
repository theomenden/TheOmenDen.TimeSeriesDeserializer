using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using TheOmenDen.TimeSeriesDeserializer.Deserialization.Converters;
using TheOmenDen.TimeSeriesDeserializer.Deserialization.Models;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Builders;

public sealed class TimeSeriesBuilder<TValue>
    : ITimeSeriesBuilder<TValue>,
      ITimeSeriesBuilderOptions<TValue>,
      ITimeSeriesBuilderPipeline<TValue>
    where TValue : notnull
{
    private JsonTypeInfo<TimeSeriesItem<TValue>>? _typeInfo;
    private JsonSerializerOptions? _options;
    private Func<CancellationToken, Task<Stream>>? _streamFactory;
    private Func<TimeSeriesItem<TValue>, bool>? _validator;
    private Func<TimeSeriesItem<TValue>, bool>? _filter;
    private Func<int, TimeSpan, int>? _batchTuner;
    private IListPool<TimeSeriesItem<TValue>>? _listPool;


    private ILoggerFactory? _loggerFactory;
    private ILogger<TimeSeriesStreamDeserializer<TValue>>? _logger;

    private TimeSeriesBuilder() { }

    public static ITimeSeriesBuilder<TValue> Create() => new TimeSeriesBuilder<TValue>();

    ITimeSeriesBuilderOptions<TValue> ITimeSeriesBuilder<TValue>.Create() => this;

    public ITimeSeriesBuilderOptions<TValue> WithContext(JsonTypeInfo<TimeSeriesItem<TValue>> typeInfo)
    {
        _typeInfo = typeInfo;
        return this;
    }

    public ITimeSeriesBuilderOptions<TValue> WithJsonStreamFactory(Func<CancellationToken, Task<Stream>> factory)
    {
        _streamFactory = factory;
        return this;
    }

    public ITimeSeriesBuilderOptions<TValue> WithLoggerFactory(ILoggerFactory factory)
    {
        _loggerFactory = factory;
        return this;
    }

    public ITimeSeriesBuilderOptions<TValue> WithLogger(ILogger<TimeSeriesStreamDeserializer<TValue>> logger)
    {
        _logger = logger;
        return this;
    }

    public ITimeSeriesBuilderOptions<TValue> WithOptions(JsonSerializerOptions options)
    {
        _options = options;

        if (!options.Converters.OfType<IntKeyDictionaryConverterFactory>().Any())
        {
            options.Converters.Add(new IntKeyDictionaryConverterFactory());
        }

        return this;
    }

    public ITimeSeriesBuilderOptions<TValue> WithListPool(IListPool<TimeSeriesItem<TValue>> pool)
    {
        _listPool = pool;
        return this;
    }

    public ITimeSeriesBuilderOptions<TValue> WithBatchTuning(Func<int, TimeSpan, int> tuner)
    {
        _batchTuner = tuner;
        return this;
    }

    public ITimeSeriesBuilderPipeline<TValue> WithValidator(Func<TimeSeriesItem<TValue>, bool> validator)
    {
        _validator = validator;
        return this;
    }

    public ITimeSeriesBuilderPipeline<TValue> WithFilter(Func<TimeSeriesItem<TValue>, bool> predicate)
    {
        _filter = predicate;
        return this;
    }

    public ITimeSeriesBuilderPipeline<TValue> Done()
    {
        if (_typeInfo is null)
        {
            if (_options is null)
            {
                throw new InvalidOperationException("Options must be set before calling Done.");
            }

            _typeInfo = JsonTypeInfo.CreateJsonTypeInfo<TimeSeriesItem<TValue>>(_options);
        }

        if (_streamFactory is null)
        {
            throw new InvalidOperationException("Stream factory must be set before calling Done.");
        }

        return this;
    }

    public async Task<IAsyncEnumerable<TimeSeriesItem<TValue>>> BuildAsync(CancellationToken cancellationToken = default)
    {
        _logger ??= _loggerFactory?.CreateLogger<TimeSeriesStreamDeserializer<TValue>>();

        var stream = await _streamFactory(cancellationToken).ConfigureAwait(false);
        var deserializer = new TimeSeriesStreamDeserializer<TValue>(_typeInfo!, _logger, _listPool, _batchTuner);

        return ApplyPipeline(deserializer.DeserializeAsync(stream, cancellationToken));
    }

    private IAsyncEnumerable<TimeSeriesItem<TValue>> ApplyPipeline(IAsyncEnumerable<TimeSeriesItem<TValue>> source)
    {
        if (_filter is not null)
        {
            source = source.Where(_filter.Invoke);
        }

        if (_validator is not null)
        {
            source = source.Where(_validator.Invoke);
        }

        return source;
    }
}