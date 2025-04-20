using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IO;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using TheOmenDen.TimeSeriesDeserializer.Deserialization.Models;
namespace TheOmenDen.TimeSeriesDeserializer.Deserialization;
public interface ITimeSeriesStreamDeserializer<TValue> where TValue : notnull
{
    IAsyncEnumerable<TimeSeriesItem<TValue>> DeserializeAsync(
        Stream stream,
        CancellationToken cancellationToken = default);
}

public sealed class TimeSeriesStreamDeserializer<TValue> : ITimeSeriesStreamDeserializer<TValue>
    where TValue : notnull
{
    private const double AdjustmentSmoothing = 0.2;
    private const int BufferSize = 8192;
    private const int MinBatchSize = 16; // Minimum number of items to read in a single batch - can be adjusted as needed
    private const int MaxBatchSize = 256; // Maximum number of items to read in a single batch - can be adjusted as needed
    private readonly JsonTypeInfo<TimeSeriesItem<TValue>> _typeInfo;
    private readonly ILogger<TimeSeriesStreamDeserializer<TValue>> _logger;
    private readonly IListPool<TimeSeriesItem<TValue>> _itemPool;
    private readonly Func<int, TimeSpan, int> _batchTuner;
    private static readonly ArrayPool<byte> _bufferPool = ArrayPool<byte>.Shared;
    private static readonly RecyclableMemoryStreamManager _streamManager = new();
    private int _adaptiveBatchSize = 64; // Initial batch size for adaptive processing

    public TimeSeriesStreamDeserializer(JsonTypeInfo<TimeSeriesItem<TValue>> typeInfo, ILogger<TimeSeriesStreamDeserializer<TValue>>? logger = null, IListPool<TimeSeriesItem<TValue>>? itemPool = null, Func<int, TimeSpan, int>? batchTuner = null)
    {
        _typeInfo = typeInfo;
        _logger = logger ?? NullLogger<TimeSeriesStreamDeserializer<TValue>>.Instance;
        _itemPool = itemPool ?? new DefaultListPool<TimeSeriesItem<TValue>>();
        _batchTuner = batchTuner ?? BatchTuningStrategies.DefaultAdaptiveStrategy();
    }

    public async IAsyncEnumerable<TimeSeriesItem<TValue>> DeserializeAsync(Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var readBuffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        await using var memoryBuffer = new ConcurrentMemoryBuffer(initialSize: BufferSize);

        JsonReaderState readerState = default;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var bytesRead = await ReadNextChunkAsync(stream, readBuffer, BufferSize, cancellationToken).ConfigureAwait(false);
                if (bytesRead == 0)
                {
                    break;
                }

                var couldAppend = await memoryBuffer.TryAppendAsync(readBuffer.AsMemory(0, bytesRead), cancellationToken).ConfigureAwait(false);

                if (!couldAppend)
                {
                    _logger.LogWarning("Buffer is full, skipping data");
                    break;
                }

                var sw = ValueBaseStopwatch.StartNew();

                var parsedItems = ParseBufferedJsonObjects(memoryBuffer.Span, ref readerState, _adaptiveBatchSize);
                var elapsed = sw.GetElapsedTime();
                _adaptiveBatchSize = _batchTuner(parsedItems.Count, elapsed);

                _logger?.LogDebug("Parsed {Count} items in {Elapsed} ms, next Adjusted batch size: {AdjustedBatchSize} items", parsedItems.Count, elapsed.TotalMilliseconds, _adaptiveBatchSize);

                foreach (var item in parsedItems)
                {
                    yield return item;
                }

                // Clear the buffer after processing
                _itemPool.Return(parsedItems);
            }
        }
        finally
        {
            // Return the buffers to the pool
            ArrayPool<byte>.Shared.Return(readBuffer);
        }
    }


    private List<TimeSeriesItem<TValue>> ParseBufferedJsonObjects(ReadOnlySpan<byte> span, ref JsonReaderState readerState, int maxItemsInBatch)
    {
        var items = _itemPool.Rent(maxItemsInBatch);
        var reader = new Utf8JsonReader(span, isFinalBlock: false, state: readerState);

        while (TryReadNextJsonObject(ref reader, out var objSlice))
        {
            if (TryDeserialize(objSlice, out var item) && item is not null)
            {
                items.Add(item);
            }

            if (items.Count >= MaxBatchSize)
            {
                break;
            }
        }

        readerState = reader.CurrentState;
        return items;
    }

    private async ValueTask<int> ReadNextChunkAsync(Stream stream, byte[] buffer, int length, CancellationToken cancellationToken)
    {
        try
        {
            return await stream.ReadAsync(buffer.AsMemory(0, length), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading from stream");
            return 0;
        }
    }

    private bool TryDeserialize(ReadOnlySpan<byte> span, out TimeSeriesItem<TValue>? item)
    {
        item = null;
        try
        {
            item = JsonSerializer.Deserialize(span, _typeInfo);
            return true;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Skipping malformed time series item");
            return false;
        }
    }

    private static bool TryReadNextJsonObject(ref Utf8JsonReader reader, out ReadOnlySpan<byte> jsonObjectSpan)
    {
        jsonObjectSpan = default;
        if (reader.TokenType == JsonTokenType.None)
        {
            reader.Read();
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            return false;
        }

        var depth = 1;
        var start = (int)reader.TokenStartIndex;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                depth++;
            }
            else if (reader.TokenType == JsonTokenType.EndObject)
            {
                depth--;
            }

            if (depth is not 0) continue;
            var end = (int)reader.BytesConsumed;
            jsonObjectSpan = reader.ValueSpan.Slice(start, end - start);
            return true;
        }
        return false;
    }
}