namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Represents common query parameters for story retrieval
/// through the Storyblok Content Delivery API v2.
/// </summary>
public abstract record StoryQueryBase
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
    /// Specifies the release from which to retrieve content.
    /// API parameter: from_release.
    /// </summary>
    public string? FromRelease { get; init; }

    /// <summary>
    /// Determines the amount of information returned for resolved internal links.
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
    /// API parameter: resolve_links_in_relations.
    /// </summary>
    public bool ResolveLinksInRelations { get; init; }

    /// <summary>
    /// Specifies relation fields to resolve using component.field notation.
    /// API parameter: resolve_relations.
    /// </summary>
    /// <remarks>
    /// Relation expansion is limited to two levels, in accordance with
    /// Storyblok's native relation resolution capabilities.
    /// References beyond this depth remain unresolved.
    /// </remarks>
    public IReadOnlyList<string> ResolveRelations { get; init; } = [];

    /// <summary>
    /// Forces second-level relation resolution when the first-level
    /// relation threshold is exceeded.
    /// API parameter: resolve_level.
    /// </summary>
    /// <remarks>
    /// The supported explicit value is 2.
    /// This parameter controls server-side relation retrieval
    /// and does not change the SDK's maximum relation expansion depth.
    /// </remarks>
    public int? ResolveLevel { get; init; }

    /// <summary>
    /// Enables additional asset metadata resolution.
    /// API parameter: resolve_assets.
    /// </summary>
    public bool ResolveAssets { get; init; }
}