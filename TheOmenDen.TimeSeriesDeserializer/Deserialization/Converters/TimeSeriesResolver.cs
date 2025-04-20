using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Converters;

public class TimeSeriesResolver<T> : DefaultJsonTypeInfoResolver
where T : notnull
{
    private readonly IJsonTypeInfoResolver _defaultResolver = JsonTypeInfoResolver.Combine(new DefaultJsonTypeInfoResolver());

    public override JsonTypeInfo GetTypeInfo(Type type, JsonSerializerOptions options)
    {
        if (type == typeof(Dictionary<int, T>))
        {
            return CreateDictionaryJsonTypeInfo(options);
        }

        return _defaultResolver.GetTypeInfo(type, options);
    }

    private JsonTypeInfo CreateDictionaryJsonTypeInfo(JsonSerializerOptions options)
    {
        var info = JsonTypeInfo.CreateJsonTypeInfo<Dictionary<int, T>>(options);
        var converter = new IntKeyDictionaryConverter<T>();
        var typedInfo = info as JsonTypeInfo<Dictionary<int, T>>;
        var converterProp = typeof(JsonTypeInfo).GetProperty("Converter");

        if (converterProp?.CanWrite ?? false)
        {
            converterProp.SetValue(typedInfo, converter);
        }

        return info;
    }
}