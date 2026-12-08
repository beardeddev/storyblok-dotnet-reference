using System.Globalization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Provides a fluent interface for constructing and executing
/// single-story queries.
/// </summary>
/// <typeparam name="T">The expected story content type.</typeparam>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-a-single-story">
/// Retrieve a Single Story</see> for the official API documentation.
/// </remarks>
public sealed class StoryQueryBuilder<T>
{
    private readonly IStoryblokClient _client;

    private StoryQuery _query = new()
    {
        Identifier = string.Empty
    };

    internal StoryQueryBuilder(IStoryblokClient client)
    {
        _client = client;
    }

    /// <summary>
    /// Retrieves a story by its full slug.
    /// </summary>
    public StoryQueryBuilder<T> WithSlug(string slug)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        _query = _query with
        {
            Identifier = slug,
            FindBy = StoryFindBy.Slug
        };

        return this;
    }

    /// <summary>
    /// Retrieves a story by its numeric ID.
    /// </summary>
    public StoryQueryBuilder<T> WithId(long id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        _query = _query with
        {
            Identifier = id.ToString(CultureInfo.InvariantCulture),
            FindBy = StoryFindBy.Id
        };

        return this;
    }

    /// <summary>
    /// Retrieves a story by its UUID.
    /// API parameter: find_by=uuid.
    /// </summary>
    public StoryQueryBuilder<T> WithUuid(Guid uuid)
    {
        _query = _query with
        {
            Identifier = uuid.ToString(),
            FindBy = StoryFindBy.Uuid
        };

        return this;
    }

    /// <summary>
    /// Specifies whether to retrieve published or draft content.
    /// API parameter: version.
    /// </summary>
    public StoryQueryBuilder<T> WithVersion(StoryVersion version)
    {
        _query = _query with { Version = version };

        return this;
    }

    /// <summary>
    /// Specifies the requested content language.
    /// API parameter: language.
    /// </summary>
    public StoryQueryBuilder<T> WithLanguage(string? language)
    {
        _query = _query with { Language = language };

        return this;
    }

    /// <summary>
    /// Specifies the fallback language for untranslated content fields.
    /// API parameter: fallback_lang.
    /// </summary>
    public StoryQueryBuilder<T> WithFallbackLanguage(string? language)
    {
        _query = _query with { FallbackLanguage = language };

        return this;
    }

    /// <summary>
    /// Specifies the amount of information returned for
    /// resolved internal story links.
    /// API parameter: resolve_links.
    /// </summary>
    public StoryQueryBuilder<T> ResolveLinks(
        LinkResolution resolution = LinkResolution.Url)
    {
        _query = _query with { ResolveLinks = resolution };

        return this;
    }

    /// <summary>
    /// Specifies the link resolution depth.
    /// Supports levels 1 and 2.
    /// API parameter: resolve_links_level.
    /// </summary>
    public StoryQueryBuilder<T> WithResolveLinksLevel(int level)
    {
        _query = _query with { ResolveLinksLevel = level };

        return this;
    }

    /// <summary>
    /// Enables link resolution within first-level related stories.
    /// Requires both link resolution and relation resolution.
    /// API parameter: resolve_links_in_relations.
    /// </summary>
    public StoryQueryBuilder<T> ResolveLinksInRelations(bool enabled = true)
    {
        _query = _query with { ResolveLinksInRelations = enabled };

        return this;
    }

    /// <summary>
    /// Specifies relation fields to resolve using component.field notation.
    /// API parameter: resolve_relations.
    /// </summary>
    public StoryQueryBuilder<T> ResolveRelations(params string[] fields)
    {
        _query = _query with
        {
            ResolveRelations = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Controls second-level relation resolution.
    /// API parameter: resolve_level.
    /// </summary>
    public StoryQueryBuilder<T> WithResolveLevel(int level)
    {
        _query = _query with { ResolveLevel = level };

        return this;
    }

    /// <summary>
    /// Includes additional asset metadata in the response.
    /// API parameter: resolve_assets.
    /// </summary>
    public StoryQueryBuilder<T> ResolveAssets(bool enabled = true)
    {
        _query = _query with { ResolveAssets = enabled };

        return this;
    }

    /// <summary>
    /// Retrieves a story version from the specified release.
    /// API parameter: from_release.
    /// </summary>
    public StoryQueryBuilder<T> FromRelease(string? releaseId)
    {
        _query = _query with { FromRelease = releaseId };

        return this;
    }

    /// <summary>
    /// Specifies the technical name of the requested content type.
    /// API parameter: content_type.
    /// </summary>
    public StoryQueryBuilder<T> WithContentType(string? contentType)
    {
        _query = _query with { ContentType = contentType };

        return this;
    }

    /// <summary>
    /// Specifies the CDN cache version as a Unix timestamp.
    /// API parameter: cv.
    /// </summary>
    public StoryQueryBuilder<T> WithCacheVersion(long? cacheVersion)
    {
        _query = _query with { CacheVersion = cacheVersion };

        return this;
    }

    /// <summary>
    /// Specifies content fields to exclude from the response.
    /// API parameter: excluding_fields.
    /// </summary>
    public StoryQueryBuilder<T> ExcludeFields(params string[] fields)
    {
        _query = _query with
        {
            ExcludingFields = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Specifies content fields to include in the response.
    /// API parameter: including_fields.
    /// </summary>
    public StoryQueryBuilder<T> IncludeFields(params string[] fields)
    {
        _query = _query with
        {
            IncludingFields = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Specifies top-level story properties to exclude from the response.
    /// API parameter: excluding_story_fields.
    /// </summary>
    public StoryQueryBuilder<T> ExcludeStoryFields(params string[] fields)
    {
        _query = _query with
        {
            ExcludingStoryFields = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Specifies experiment variant mappings for related stories.
    /// API parameter: resolve_experiment_variants.
    /// </summary>
    public StoryQueryBuilder<T> ResolveExperimentVariants(string? mappings)
    {
        _query = _query with { ResolveExperimentVariants = mappings };

        return this;
    }

    /// <summary>
    /// Includes taxonomy terms assigned to the story.
    /// API parameter: with_taxonomy_terms.
    /// </summary>
    public StoryQueryBuilder<T> WithTaxonomyTerms(bool enabled = true)
    {
        _query = _query with { WithTaxonomyTerms = enabled };

        return this;
    }

    /// <summary>
    /// Validates and returns the constructed query.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The query parameters are invalid or incomplete.
    /// </exception>
    public StoryQuery Build()
    {
        if (string.IsNullOrWhiteSpace(_query.Identifier))
        {
            throw new InvalidOperationException(
                "A story identifier must be specified.");
        }

        if (_query.ResolveLinksLevel is not null and not (1 or 2))
        {
            throw new InvalidOperationException(
                "Link resolution level must be 1 or 2.");
        }

        if (_query.ResolveLinksInRelations &&
            (_query.ResolveLinks == LinkResolution.None ||
             _query.ResolveRelations.Count == 0))
        {
            throw new InvalidOperationException(
                "Resolving links in relations requires both " +
                "link resolution and relation resolution.");
        }

        return _query;
    }

    /// <summary>
    /// Executes the constructed query and retrieves the story
    /// with strongly typed content.
    /// </summary>
    /// <param name="cancellationToken">
    /// Token used to cancel the request.
    /// </param>
    /// <returns>The requested story, or null if not found.</returns>
    public Task<Story<T>?> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        return _client.GetStoryAsync<T>(Build(), cancellationToken);
    }
}
