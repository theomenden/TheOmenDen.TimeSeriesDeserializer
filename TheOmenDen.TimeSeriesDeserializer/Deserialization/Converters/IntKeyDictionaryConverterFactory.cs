using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Converters;

public sealed class IntKeyDictionaryConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        if (!typeToConvert.IsGenericType)
        {
            return false;
        }

        var typeDef = typeToConvert.GetGenericTypeDefinition();
        var args = typeToConvert.GetGenericArguments();
        return typeDef == typeof(Dictionary<,>) && args[0] == typeof(int);
    }

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var valueType = typeToConvert.GetGenericArguments()[1];
        var converterType = typeof(IntKeyDictionaryConverter<>).MakeGenericType(valueType);
        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }
}