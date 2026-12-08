using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Models;

/// <summary>
/// Represents the base type for Storyblok content components.
/// </summary>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/concepts/fields">
/// Storyblok Fields</see> for details about content fields.
/// </remarks>
public abstract class Component
{
    /// <summary>
    /// Unique identifier of the component instance.
    /// </summary>
    [JsonPropertyName("_uid")]
    public Guid Uuid { get; init; }

    /// <summary>
    /// Technical name of the component schema.
    /// Used as the polymorphic deserialization discriminator.
    /// </summary>
    [JsonPropertyName("component")]
    public string ComponentName { get; init; } = string.Empty;

    /// <summary>
    /// Editable markup used by the Storyblok Visual Editor.
    /// Available when retrieving content for visual editing.
    /// </summary>
    [JsonPropertyName("_editable")]
    public string? Editable { get; init; }
}