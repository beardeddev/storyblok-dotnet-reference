namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Represents the query parameters for retrieving a single story
/// through the Storyblok Content Delivery API v2.
/// </summary>
/// <remarks>
/// Endpoint: GET /v2/cdn/stories/:identifier.
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-a-single-story">
/// Retrieve a Single Story</see> for the official API documentation.
/// </remarks>
public sealed record StoryQuery
{
    /// <summary>
    /// The numeric ID, UUID or full slug of the story to retrieve.
    /// </summary>
    public required string Identifier { get; init; }

    /// <summary>
    /// Specifies how the story identifier is interpreted.
    /// UUID-based retrieval requires find_by=uuid.
    /// API parameter: find_by.
    /// </summary>
    public StoryFindBy FindBy { get; init; } = StoryFindBy.Slug;

    /// <summary>
    /// Specifies whether to retrieve published or draft content.
    /// Draft content requires a preview access token.
    /// API parameter: version.
    /// </summary>
    public StoryVersion Version { get; init; } = StoryVersion.Published;

    /// <summary>
    /// Determines the amount of information returned for resolved
    /// internal story links.
    /// Resolved links are returned separately in the links collection.
    /// API parameter: resolve_links.
    /// </summary>
    public LinkResolution ResolveLinks { get; init; }

    /// <summary>
    /// Specifies the depth of link resolution.
    /// Supported levels are 1 and 2.
    /// API parameter: resolve_links_level.
    /// </summary>
    public int? ResolveLinksLevel { get; init; }

    /// <summary>
    /// Enables link resolution within first-level related stories.
    /// Requires both link resolution and relation resolution.
    /// Links within second-level relations are not supported.
    /// API parameter: resolve_links_in_relations.
    /// </summary>
    public bool ResolveLinksInRelations { get; init; }

    /// <summary>
    /// Specifies the relation fields to resolve using component.field
    /// notation, for example settings.main_navigation.
    /// Resolved stories are returned separately in the rels collection.
    /// API parameter: resolve_relations.
    /// </summary>
    public IReadOnlyList<string> ResolveRelations { get; init; } = [];

    /// <summary>
    /// Set to 2 to force second-level relation resolution when
    /// the first-level relation threshold is exceeded.
    /// API parameter: resolve_level.
    /// </summary>
    public int? ResolveLevel { get; init; }

    /// <summary>
    /// Includes additional asset metadata in the response.
    /// Resolved asset information is returned in the assets collection.
    /// API parameter: resolve_assets.
    /// </summary>
    public bool ResolveAssets { get; init; }

    /// <summary>
    /// The ID of the release from which to retrieve the story version.
    /// API parameter: from_release.
    /// </summary>
    public string? FromRelease { get; init; }

    /// <summary>
    /// The technical name of the requested content type.
    /// API parameter: content_type.
    /// </summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// The CDN cache version represented as a Unix timestamp.
    /// Used to retrieve content associated with a specific cache version.
    /// API parameter: cv.
    /// </summary>
    public long? CacheVersion { get; init; }

    /// <summary>
    /// The language in which to retrieve the story content.
    /// API parameter: language.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// The fallback language used for untranslated content fields.
    /// Regional fallback language codes use underscores.
    /// API parameter: fallback_lang.
    /// </summary>
    public string? FallbackLanguage { get; init; }

    /// <summary>
    /// Specifies the content fields to exclude from the response.
    /// API parameter: excluding_fields.
    /// </summary>
    public IReadOnlyList<string> ExcludingFields { get; init; } = [];

    /// <summary>
    /// Specifies the content fields to include in the response.
    /// Takes precedence over ExcludingFields.
    /// API parameter: including_fields.
    /// </summary>
    public IReadOnlyList<string> IncludingFields { get; init; } = [];

    /// <summary>
    /// Specifies the top-level story properties to exclude
    /// from the response, rather than fields within the content object.
    /// API parameter: excluding_story_fields.
    /// </summary>
    public IReadOnlyList<string> ExcludingStoryFields { get; init; } = [];

    /// <summary>
    /// Specifies comma-separated original_uuid:variant_uuid mappings
    /// for resolving experiment variants in related stories.
    /// API parameter: resolve_experiment_variants.
    /// </summary>
    public string? ResolveExperimentVariants { get; init; }

    /// <summary>
    /// Includes taxonomy terms assigned to the story.
    /// API parameter: with_taxonomy_terms.
    /// </summary>
    public bool WithTaxonomyTerms { get; init; }
}