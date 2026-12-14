using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.Reddit.Models;

/// <summary>
/// Конвертер, который читает long из числа или строки.
/// Нужен для PullPush, где created_utc иногда приходит строкой.
/// </summary>
internal class FlexibleLongConverter : JsonConverter<long?>
{
    public override long? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => reader.GetInt64(),
            JsonTokenType.String => long.TryParse(reader.GetString(), out var v) ? v : null,
            JsonTokenType.Null => null,
            _ => null
        };
    }

    public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
            writer.WriteNumberValue(value.Value);
        else
            writer.WriteNullValue();
    }
}
