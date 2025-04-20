using System.Collections.Generic;
namespace TheOmenDen.TimeSeriesDeserializer.Deserialization;

public interface IListPool<T>
{
    List<T> Rent(int sizeHint = 0);
    void Return(List<T> list);
}