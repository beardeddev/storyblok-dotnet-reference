using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Models;

/// <summary>
/// Represents an asset referenced by Storyblok content.
/// </summary>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/concepts/assets">
/// Manage Assets</see> for asset handling and metadata.
/// </remarks>
public sealed class Asset
{
    /// <summary>
    /// Numeric identifier of the asset.
    /// </summary>
    [JsonPropertyName("id")]
    public long? Id { get; init; }

    /// <summary>
    /// Asset URL.
    /// </summary>
    [JsonPropertyName("filename")]
    public string? Filename { get; init; }

    /// <summary>
    /// Asset name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Alternative text for the asset.
    /// </summary>
    [JsonPropertyName("alt")]
    public string? Alt { get; init; }

    /// <summary>
    /// Asset title.
    /// </summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>
    /// Focal point used by the Storyblok Image Service.
    /// </summary>
    [JsonPropertyName("focus")]
    public string? Focus { get; init; }

    /// <summary>
    /// Original source of the asset.
    /// </summary>
    [JsonPropertyName("source")]
    public string? Source { get; init; }

    /// <summary>
    /// Copyright information.
    /// </summary>
    [JsonPropertyName("copyright")]
    public string? Copyright { get; init; }

    /// <summary>
    /// Identifies the Storyblok field type.
    /// </summary>
    [JsonPropertyName("fieldtype")]
    public string? FieldType { get; init; }

    /// <summary>
    /// Indicates whether the asset uses an external URL.
    /// </summary>
    [JsonPropertyName("is_external_url")]
    public bool IsExternalUrl { get; init; }

    /// <summary>
    /// Standard and custom asset metadata.
    /// </summary>
    [JsonPropertyName("meta_data")]
    public Dictionary<string, JsonElement>? Metadata { get; init; }
}
