using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Models;

/// <summary>
/// Represents the raw response returned by the
/// multiple-story endpoint.
/// </summary>
internal sealed class StoriesResponse
{
    [JsonPropertyName("stories")]
    public required JsonArray Stories { get; init; }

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