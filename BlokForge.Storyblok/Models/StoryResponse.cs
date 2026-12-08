using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Models;

/// <summary>
/// Represents the raw response returned by the single-story endpoint.
/// </summary>
/// <remarks>
/// Relations and links are resolved before the story is deserialized
/// into its final strongly typed representation.
/// </remarks>
internal sealed class StoryResponse
{
    [JsonPropertyName("story")]
    public required JsonObject Story { get; init; }

    [JsonPropertyName("cv")]
    public long CacheVersion { get; init; }

    [JsonPropertyName("rels")]
    public JsonArray? Relations { get; init; }

    [JsonPropertyName("links")]
    public JsonArray? Links { get; init; }

    [JsonPropertyName("assets")]
    public JsonArray? Assets { get; init; }

    [JsonPropertyName("rel_uuids")]
    public IReadOnlyList<Guid>? RelationUuids { get; init; }

    [JsonPropertyName("link_uuids")]
    public IReadOnlyList<Guid>? LinkUuids { get; init; }
}