using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Serialization;

/// <summary>
/// Deserializes optional Storyblok date/time fields.
/// Empty strings are treated as null.
/// </summary>
internal sealed class NullableStoryblokDateTimeConverter : JsonConverter<DateTime?>
{
    private static readonly StoryblokDateTimeConverter Converter = new();

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null ||
            reader.TokenType == JsonTokenType.String && reader.GetString() == string.Empty)
        {
            return null;
        }

        return Converter.Read(ref reader, typeof(DateTime), options);
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteStringValue(value.Value);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}