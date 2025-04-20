using System.Collections.Concurrent;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization;

/// <summary>
/// A default implementation of <see cref="IListPool{T}" />.
/// </summary>
/// <typeparam name="T"></typeparam>
/// <seealso cref="IListPool{T}" />
public sealed class DefaultListPool<T> : IListPool<T>
{
    private readonly ConcurrentBag<List<T>> _pool = new();
    private const int DefaultSize = 64;

    /// <summary>
    /// Attempts to rent a list from the pool. If no list is available, a new one is created with the specified <paramref name="sizeHint" />.>
    /// </summary>
    /// <param name="sizeHint">The size hint.</param>
    /// <returns></returns>
    public List<T> Rent(int sizeHint = 0)
    {
        if (!_pool.TryTake(out var list))
        {
            return new List<T>(sizeHint > 0 ? sizeHint : DefaultSize);
        }

        list.Clear();
        return list;
    }

    /// <summary>
    /// Returns the specified <paramref name="list" /> to the pool.
    /// </summary>
    /// <param name="list">The list.</param>
    /// <exception cref="System.ArgumentNullException"></exception>
    public void Return(List<T> list)
    {
        if (list == null) ArgumentNullException.ThrowIfNull(list);
        list.Clear();
        _pool.Add(list);
    }
}