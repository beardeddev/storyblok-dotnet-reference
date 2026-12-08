using System.Text.Json;
using System.Text.Json.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Serialization;


/// <summary>
/// Deserializes Storyblok components into their registered CLR types
/// using the component field as the type discriminator.
/// </summary>
/// <remarks>
/// See <see href="https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/converters-how-to">
/// Custom JSON converters</see> for the underlying serialization mechanism.
/// </remarks>
internal sealed class ComponentJsonConverter : JsonConverter<Component>
{
    private readonly IReadOnlyDictionary<string, Type> _components;

    public ComponentJsonConverter(
        IReadOnlyDictionary<string, Type> components)
    {
        _components = new Dictionary<string, Type>(
            components,
            StringComparer.Ordinal);
    }

    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert == typeof(Component);
    }

    public override Component Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);

        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException(
                "Expected a Storyblok component object.");
        }

        if (!root.TryGetProperty("component", out var discriminator) ||
            discriminator.ValueKind != JsonValueKind.String)
        {
            throw new JsonException(
                "The Storyblok component discriminator is missing.");
        }

        var componentName = discriminator.GetString();

        if (string.IsNullOrWhiteSpace(componentName))
        {
            throw new JsonException(
                "The Storyblok component name is empty.");
        }

        if (!_components.TryGetValue(componentName, out var componentType))
        {
            throw new JsonException(
                $"Storyblok component '{componentName}' is not registered.");
        }

        return root.Deserialize(componentType, options) as Component
            ?? throw new JsonException(
                $"Unable to deserialize component '{componentName}'.");
    }

    public override void Write(
        Utf8JsonWriter writer,
        Component value,
        JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(
            writer,
            value,
            value.GetType(),
            options);
    }
}