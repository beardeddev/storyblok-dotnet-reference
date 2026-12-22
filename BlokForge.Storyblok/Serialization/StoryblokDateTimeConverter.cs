using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Serialization;

/// <summary>
/// Deserializes Storyblok date/time fields and standard ISO timestamps.
/// </summary>
internal sealed class StoryblokDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Expected a date/time string.");
        }

        if (reader.TryGetDateTime(out var value))
        {
            return value;
        }

        if (DateTime.TryParseExact(
                reader.GetString(),
                "yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out value))
        {
            return value;
        }

        throw new JsonException("Invalid Storyblok date/time value.");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }
}