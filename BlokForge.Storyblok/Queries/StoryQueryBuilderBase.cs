namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Provides common fluent query configuration for single-story
/// and multiple-story retrieval.
/// </summary>
/// <typeparam name="TQuery">The concrete story query type.</typeparam>
/// <typeparam name="TBuilder">The concrete fluent query builder type.</typeparam>
public abstract class StoryQueryBuilderBase<TQuery, TBuilder>
    where TQuery : StoryQueryBase
    where TBuilder : StoryQueryBuilderBase<TQuery, TBuilder>
{
    private protected readonly IStoryblokClient _client;
    private protected TQuery _query;

    private protected StoryQueryBuilderBase(IStoryblokClient client, TQuery query)
    {
        _client = client;
        _query = query;
    }

    /// <summary>
    /// Specifies whether to retrieve published or draft content.
    /// API parameter: version.
    /// </summary>
    public TBuilder WithVersion(StoryVersion version)
    {
        _query = _query with { Version = version };

        return (TBuilder)this;
    }

    /// <summary>
    /// Specifies the requested content language.
    /// API parameter: language.
    /// </summary>
    public TBuilder WithLanguage(string? language)
    {
        _query = _query with { Language = language };

        return (TBuilder)this;
    }

    /// <summary>
    /// Specifies the fallback language for untranslated content fields.
    /// API parameter: fallback_lang.
    /// </summary>
    public TBuilder WithFallbackLanguage(string? language)
    {
        _query = _query with { FallbackLanguage = language };

        return (TBuilder)this;
    }

    /// <summary>
    /// Specifies the amount of information returned for
    /// resolved internal story links.
    /// API parameter: resolve_links.
    /// </summary>
    public TBuilder ResolveLinks(LinkResolution resolution = LinkResolution.Url)
    {
        _query = _query with { ResolveLinks = resolution };

        return (TBuilder)this;
    }

    /// <summary>
    /// Specifies the link resolution depth.
    /// Supports levels 1 and 2.
    /// API parameter: resolve_links_level.
    /// </summary>
    public TBuilder WithResolveLinksLevel(int level)
    {
        _query = _query with { ResolveLinksLevel = level };

        return (TBuilder)this;
    }

    /// <summary>
    /// Enables link resolution within first-level related stories.
    /// Requires both link resolution and relation resolution.
    /// API parameter: resolve_links_in_relations.
    /// </summary>
    public TBuilder ResolveLinksInRelations(bool enabled = true)
    {
        _query = _query with { ResolveLinksInRelations = enabled };

        return (TBuilder)this;
    }

    /// <summary>
    /// Specifies relation fields to resolve using component.field notation.
    /// API parameter: resolve_relations.
    /// </summary>
    public TBuilder ResolveRelations(params string[] fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        _query = _query with
        {
            ResolveRelations = Array.AsReadOnly(fields.ToArray())
        };

        return (TBuilder)this;
    }

    /// <summary>
    /// Controls second-level relation resolution.
    /// API parameter: resolve_level.
    /// </summary>
    public TBuilder WithResolveLevel(int level)
    {
        _query = _query with { ResolveLevel = level };

        return (TBuilder)this;
    }

    /// <summary>
    /// Includes additional asset metadata in the response.
    /// API parameter: resolve_assets.
    /// </summary>
    public TBuilder ResolveAssets(bool enabled = true)
    {
        _query = _query with { ResolveAssets = enabled };

        return (TBuilder)this;
    }

    /// <summary>
    /// Retrieves content from the specified release.
    /// API parameter: from_release.
    /// </summary>
    public TBuilder FromRelease(string? releaseId)
    {
        _query = _query with { FromRelease = releaseId };

        return (TBuilder)this;
    }

    /// <summary>
    /// Specifies the technical name of the requested content type.
    /// API parameter: content_type.
    /// </summary>
    public TBuilder WithContentType(string? contentType)
    {
        _query = _query with { ContentType = contentType };

        return (TBuilder)this;
    }

    /// <summary>
    /// Specifies the CDN cache version as a Unix timestamp.
    /// API parameter: cv.
    /// </summary>
    public TBuilder WithCacheVersion(long? cacheVersion)
    {
        _query = _query with { CacheVersion = cacheVersion };

        return (TBuilder)this;
    }
}