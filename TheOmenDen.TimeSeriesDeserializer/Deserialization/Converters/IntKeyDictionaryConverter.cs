using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheOmenDen.TimeSeriesDeserializer.Deserialization.Converters;
/// <summary>
/// <inheritdoc cref="JsonConverter{T}"></inheritdoc>
/// </summary>
public sealed class IntKeyDictionaryConverter<TValue> : JsonConverter<Dictionary<int, TValue>>
{
    /// <summary>
    /// Reads and converts the JSON to a <see cref="Dictionary{TKey, TValue}"/> with <see langword="int" /> keys.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">An object that specifies serialization options to use.</param>
    /// <returns>
    /// The converted value.
    /// </returns>
    /// <exception cref="JsonException">Expected start object token but found {reader.TokenType}.</exception>
    public override Dictionary<int, TValue>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected start object token but found {reader.TokenType}.");
        }

        var result = new Dictionary<int, TValue>();

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return result;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException($"Expected property name but found {reader.TokenType}");
            }

            var keyStr = reader.GetString();

            if (!int.TryParse(keyStr, out var key))
            {
                throw new JsonException($"Expected integer key but found {keyStr}");
            }

            reader.Read();
            var value = JsonSerializer.Deserialize<TValue>(ref reader, options);
            result.TryAdd(key, value);
        }

        throw new JsonException("Expected end object token but found none");
    }

    /// <summary>
    /// Writes the specified value to the writer.
    /// </summary>
    /// <param name="writer">The writer to write to.</param>
    /// <param name="value">The value to convert to JSON.</param>
    /// <param name="options">An object that specifies serialization options to use.</param>
    /// <exception cref="NotImplementedException"></exception>
    /// <exception cref="ArgumentException">The specified property name is too large.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="writer" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">Validation is enabled, and this write operation would produce invalid JSON.</exception>
    /// <exception cref="NotSupportedException">There is no compatible <see cref="JsonConverter" /> for <typeparamref name="TValue" /> or its serializable members.</exception>
    public override void Write(Utf8JsonWriter writer, Dictionary<int, TValue> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach (var kvp in value)
        {
            writer.WritePropertyName(kvp.Key.ToString());
            JsonSerializer.Serialize(writer, kvp.Value, options);
        }
        writer.WriteEndObject();
    }
}