using System.Buffers;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization;

/// <summary>
/// A naive attempt to create a thread-safe memory buffer for deserialization and accumulating bytes from streams.
/// </summary>
/// <seealso cref="System.IAsyncDisposable" />
public sealed class ConcurrentMemoryBuffer(int initialSize = 16 * 1024, int maxSize = 1024 * 1024) : IAsyncDisposable
{
    private IMemoryOwner<byte> _memoryOwner = MemoryPool<byte>.Shared.Rent(initialSize);
    private int _length = 0;
    private int _maxSize = maxSize;
    private bool _disposed;
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// Optional error callback for capturing buffer exceptions
    /// </summary>
    public Action<Exception> OnError { get; set; } = _ => { };

    /// <summary>
    /// Gets the number of bytes currently in the buffer.
    /// </summary>
    /// <value>
    /// The length.
    /// </value>
    public int Length => Volatile.Read(ref _length);

    /// <summary>
    /// Tries to append <paramref name="data" /> to the buffer without blocking.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<bool> TryAppendAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return AppendInternal(data.Span);
        }
        catch (Exception ex)
        {
            OnError?.Invoke(ex);
            return false;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Tries to append <paramref name="data" /> to the buffer without blocking. 
    /// </summary>
    /// <param name="data">The data.</param>
    /// <returns>If the buffer is full <see langword="false" />; otherwise, <see langword="true" />.</returns>
    public bool TryAppend(ReadOnlySpan<byte> data)
    {
        if (!_lock.Wait(0)) return false;

        try
        {
            return AppendInternal(data);
        }
        catch (Exception ex)
        {
            OnError?.Invoke(ex);
            return false;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Removes specified number of bytes (<paramref name="count" />) from the start of the buffer.
    /// </summary>
    /// <param name="count">The count.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task RemovePrefixAsync(int count, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (count >= _length)
            {
                _length = 0;
                return;
            }

            var remaining = Length - count;
            _memoryOwner.Memory.Slice(count, remaining).CopyTo(_memoryOwner.Memory);
            Interlocked.Exchange(ref _length, remaining);
        }
        catch (Exception ex)
        {
            OnError?.Invoke(ex);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Clears and resets the buffer's memory.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            _memoryOwner.Memory.Span[.._length].Clear();
            _length = 0;
        }
        catch (Exception ex)
        {
            OnError?.Invoke(ex);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            _memoryOwner.Dispose();
            _memoryOwner = MemoryPool<byte>.Shared.Rent(_maxSize);
            _length = 0;
        }
        catch (Exception ex)
        {
            OnError?.Invoke(ex);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Gets the current contents of the buffer as a <see cref="Memory{T}" />.
    /// </summary>
    public Memory<byte> Memory => _memoryOwner.Memory[.._length];

    /// <summary>
    /// Gets the current contents of the buffer as a <see cref="Span{T}" />.
    /// </summary>
    public Span<byte> Span => _memoryOwner.Memory.Span[.._length];

    /// <summary>
    /// Gets a copy of the buffer contents as a <seealso cref="byte"/> <see cref="Array"/>.
    /// </summary>
    /// <exception cref="System.InvalidOperationException">Failed to copy memory to array</exception>
    public byte[] ToArray()
    {
        var copy = new byte[_length];

        if (!_memoryOwner.Memory.TryCopyTo(copy))
        {
            // This should never happen, but if it does, we need to throw an exception.
            throw new InvalidOperationException("Failed to copy memory to array");
        }
        return copy;
    }

    private bool AppendInternal(ReadOnlySpan<byte> data)
    {
        var newLength = _length + data.Length;

        if (newLength > _maxSize)
        {
            OnError?.Invoke(new InvalidOperationException("Buffer overflow"));
            return false;
        }

        EnsureCapacity(newLength);
        data.CopyTo(_memoryOwner.Memory.Span[.._length]);
        Interlocked.Exchange(ref _length, newLength);
        return true;
    }

    private void EnsureCapacity(int size)
    {
        if (_memoryOwner.Memory.Length >= size)
        {
            return;
        }

        var newOwner = MemoryPool<byte>.Shared.Rent(size * 2);
        _memoryOwner.Memory[.._length].CopyTo(newOwner.Memory);
        _memoryOwner?.Dispose();
        _memoryOwner = newOwner;
    }

    /// <summary>
    /// Disposes the Memory Buffer and returns its memory to the pool.
    /// </summary>
    /// <remarks> <see cref="IAsyncDisposable" /> for more information. </remarks>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await _lock.WaitAsync().ConfigureAwait(false);
        _memoryOwner?.Dispose();
        _length = 0; // Reset buffer length to zero to prevent future attempts to read from an already disposed memory buffer
        _disposed = true;
        _lock?.Release();
        _lock?.Dispose();
    }
}