using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Models;

/// <summary>
/// Represents a story retrieved from the Storyblok
/// Content Delivery API with strongly typed content.
/// </summary>
/// <typeparam name="T">The story content type.</typeparam>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-a-single-story">
/// Retrieve a Single Story</see> for the official API documentation.
/// </remarks>
public sealed class Story<T>
{
    /// <summary>
    /// Numeric identifier of the story.
    /// </summary>
    [JsonPropertyName("id")]
    public long Id { get; init; }

    /// <summary>
    /// Universally unique identifier of the story.
    /// </summary>
    [JsonPropertyName("uuid")]
    public Guid Uuid { get; init; }

    /// <summary>
    /// Display name of the story.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Slug of the story within its parent folder.
    /// </summary>
    [JsonPropertyName("slug")]
    public string Slug { get; init; } = string.Empty;

    /// <summary>
    /// Full slug, including the parent folder hierarchy.
    /// </summary>
    [JsonPropertyName("full_slug")]
    public string FullSlug { get; init; } = string.Empty;

    /// <summary>
    /// Strongly typed content of the story.
    /// </summary>
    [JsonPropertyName("content")]
    public required T Content { get; init; }

    /// <summary>
    /// Date and time when the story was created.
    /// </summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>
    /// Date and time when the story was last updated.
    /// </summary>
    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    /// <summary>
    /// Date and time when the story was last published.
    /// </summary>
    [JsonPropertyName("published_at")]
    public DateTimeOffset? PublishedAt { get; init; }

    /// <summary>
    /// Date and time when the story was first published.
    /// </summary>
    [JsonPropertyName("first_published_at")]
    public DateTimeOffset? FirstPublishedAt { get; init; }

    /// <summary>
    /// Optional date used for chronological sorting.
    /// </summary>
    [JsonPropertyName("sort_by_date")]
    public DateTimeOffset? SortByDate { get; init; }

    /// <summary>
    /// Numeric identifier of the parent folder.
    /// </summary>
    [JsonPropertyName("parent_id")]
    public long? ParentId { get; init; }

    /// <summary>
    /// Position of the story within its parent folder.
    /// </summary>
    [JsonPropertyName("position")]
    public int? Position { get; init; }

    /// <summary>
    /// Indicates whether the story is the root page of its folder.
    /// </summary>
    [JsonPropertyName("is_startpage")]
    public bool IsStartpage { get; init; }

    /// <summary>
    /// Identifier shared by stories belonging to the same alternate group.
    /// </summary>
    [JsonPropertyName("group_id")]
    public Guid? GroupId { get; init; }

    /// <summary>
    /// Identifier of the associated release, when applicable.
    /// </summary>
    [JsonPropertyName("release_id")]
    public long? ReleaseId { get; init; }

    /// <summary>
    /// Language of the returned story content.
    /// </summary>
    [JsonPropertyName("lang")]
    public string? Language { get; init; }

    /// <summary>
    /// Custom path configured for the story.
    /// </summary>
    [JsonPropertyName("path")]
    public string? Path { get; init; }

    /// <summary>
    /// Full slug of the story in the default language.
    /// </summary>
    [JsonPropertyName("default_full_slug")]
    public string? DefaultFullSlug { get; init; }

    /// <summary>
    /// Tags assigned to the story.
    /// </summary>
    [JsonPropertyName("tag_list")]
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>
    /// Alternate stories associated with the current story.
    /// </summary>
    [JsonPropertyName("alternates")]
    public IReadOnlyList<JsonElement>? Alternates { get; init; }

    /// <summary>
    /// Translated slugs associated with the story.
    /// </summary>
    [JsonPropertyName("translated_slugs")]
    public IReadOnlyList<JsonElement>? TranslatedSlugs { get; init; }

    /// <summary>
    /// Additional story metadata.
    /// </summary>
    [JsonPropertyName("meta_data")]
    public JsonElement? Metadata { get; init; }
}