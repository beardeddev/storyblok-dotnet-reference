namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Represents the query parameters for retrieving multiple stories
/// through the Storyblok Content Delivery API v2.
/// </summary>
/// <remarks>
/// Endpoint: GET /v2/cdn/stories.
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-multiple-stories">
/// Retrieve Multiple Stories</see> for the official API documentation.
/// </remarks>
public sealed record StoriesQuery
{
    /// <summary>
    /// Specifies whether to retrieve published or draft content.
    /// API parameter: version.
    /// </summary>
    public StoryVersion Version { get; init; } = StoryVersion.Published;

    /// <summary>
    /// Specifies the technical name of the requested content type.
    /// API parameter: content_type.
    /// </summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// Filters stories by their full slug prefix.
    /// API parameter: starts_with.
    /// </summary>
    public string? StartsWith { get; init; }

    /// <summary>
    /// Specifies the requested content language.
    /// API parameter: language.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Specifies the fallback language for untranslated content fields.
    /// API parameter: fallback_lang.
    /// </summary>
    public string? FallbackLanguage { get; init; }

    /// <summary>
    /// Specifies the CDN cache version as a Unix timestamp.
    /// API parameter: cv.
    /// </summary>
    public long? CacheVersion { get; init; }

    /// <summary>
    /// Specifies the page number to retrieve, starting at 1.
    /// API parameter: page.
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// Specifies the number of stories per page.
    /// API parameter: per_page.
    /// </summary>
    public int PageSize { get; init; } = 25;
    
    /// <summary>
    /// Determines the amount of information returned for resolved internal links.
    /// </summary>
    public LinkResolution ResolveLinks { get; init; }

    /// <summary>
    /// Specifies the depth of link resolution.
    /// Supported levels are 1 and 2.
    /// </summary>
    public int? ResolveLinksLevel { get; init; }

    /// <summary>
    /// Enables link resolution within first-level related stories.
    /// </summary>
    public bool ResolveLinksInRelations { get; init; }

    /// <summary>
    /// Specifies relation fields to resolve using component.field notation.
    /// </summary>
    public IReadOnlyList<string> ResolveRelations { get; init; } = [];

    /// <summary>
    /// Controls second-level relation resolution.
    /// </summary>
    public int? ResolveLevel { get; init; }
    
    /// <summary>
    /// Specifies ordered sorting criteria for the returned stories.
    /// API parameter: sort_by.
    /// </summary>
    public IReadOnlyList<StorySort> SortBy { get; init; } = [];
    
    /// <summary>
    /// Specifies filters applied to story content fields.
    /// API parameter: filter_query.
    /// </summary>
    public IReadOnlyList<StoryFilter> Filters { get; init; } = [];
    
    /// <summary>
    /// Specifies filters combined using logical OR.
    /// API parameter: filter_query[__or].
    /// </summary>
    public IReadOnlyList<StoryFilter> AnyFilters { get; init; } = [];
    
    /// <summary>
    /// Retrieves stories by their numeric identifiers.
    /// API parameter: by_ids.
    /// </summary>
    public IReadOnlyList<long> Ids { get; init; } = [];

    /// <summary>
    /// Retrieves stories by their UUIDs.
    /// API parameter: by_uuids or by_uuids_ordered.
    /// </summary>
    public IReadOnlyList<Guid> Uuids { get; init; } = [];

    /// <summary>
    /// Preserves the order of the specified UUIDs.
    /// API parameter: by_uuids_ordered.
    /// </summary>
    public bool PreserveUuidOrder { get; init; }
    
    /// <summary>
    /// Specifies the release from which to retrieve stories.
    /// API parameter: from_release.
    /// </summary>
    public string? FromRelease { get; init; }
    
    /// <summary>
    /// Includes additional asset metadata in the response.
    /// API parameter: resolve_assets.
    /// </summary>
    public bool ResolveAssets { get; init; }
}