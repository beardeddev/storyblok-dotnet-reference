using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Provides a fluent interface for constructing and executing
/// multiple-story queries.
/// </summary>
/// <typeparam name="T">The expected story content type.</typeparam>
public sealed class StoriesQueryBuilder<T>
{
    private readonly IStoryblokClient _client;

    private StoriesQuery _query = new();

    internal StoriesQueryBuilder(IStoryblokClient client)
    {
        _client = client;
    }

    /// <summary>
    /// Specifies whether to retrieve published or draft content.
    /// </summary>
    public StoriesQueryBuilder<T> WithVersion(StoryVersion version)
    {
        _query = _query with { Version = version };

        return this;
    }

    /// <summary>
    /// Specifies the technical name of the requested content type.
    /// </summary>
    public StoriesQueryBuilder<T> WithContentType(string? contentType)
    {
        _query = _query with { ContentType = contentType };

        return this;
    }

    /// <summary>
    /// Filters stories by their full slug prefix.
    /// </summary>
    public StoriesQueryBuilder<T> StartsWith(string? prefix)
    {
        _query = _query with { StartsWith = prefix };

        return this;
    }

    /// <summary>
    /// Specifies the requested content language.
    /// </summary>
    public StoriesQueryBuilder<T> WithLanguage(string? language)
    {
        _query = _query with { Language = language };

        return this;
    }

    /// <summary>
    /// Specifies the fallback language for untranslated content fields.
    /// </summary>
    public StoriesQueryBuilder<T> WithFallbackLanguage(
        string? language)
    {
        _query = _query with { FallbackLanguage = language };

        return this;
    }

    /// <summary>
    /// Specifies the CDN cache version as a Unix timestamp.
    /// </summary>
    public StoriesQueryBuilder<T> WithCacheVersion(long? cacheVersion)
    {
        _query = _query with { CacheVersion = cacheVersion };

        return this;
    }

    /// <summary>
    /// Specifies the page number to retrieve, starting at 1.
    /// </summary>
    public StoriesQueryBuilder<T> WithPage(int page)
    {
        _query = _query with { Page = page };

        return this;
    }

    /// <summary>
    /// Specifies the number of stories per page.
    /// </summary>
    public StoriesQueryBuilder<T> WithPageSize(int pageSize)
    {
        _query = _query with { PageSize = pageSize };

        return this;
    }

    /// <summary>
    /// Validates and returns the constructed query.
    /// </summary>
    public StoriesQuery Build()
    {
        StoriesQueryValidator.Validate(_query);

        return _query;
    }

    /// <summary>
    /// Executes the constructed query and retrieves
    /// a paginated collection of strongly typed stories.
    /// </summary>
    public Task<StoryCollection<T>> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        return _client.GetStoriesAsync<T>(
            Build(),
            cancellationToken);
    }
    
    /// <summary>
    /// Specifies the amount of information returned for resolved internal links.
    /// </summary>
    public StoriesQueryBuilder<T> ResolveLinks(LinkResolution resolution = LinkResolution.Url)
    {
        _query = _query with { ResolveLinks = resolution };

        return this;
    }

    /// <summary>
    /// Specifies the link resolution depth.
    /// </summary>
    public StoriesQueryBuilder<T> WithResolveLinksLevel(int level)
    {
        _query = _query with { ResolveLinksLevel = level };

        return this;
    }

    /// <summary>
    /// Enables link resolution within first-level related stories.
    /// </summary>
    public StoriesQueryBuilder<T> ResolveLinksInRelations(bool enabled = true)
    {
        _query = _query with { ResolveLinksInRelations = enabled };

        return this;
    }

    /// <summary>
    /// Specifies relation fields to resolve using component.field notation.
    /// </summary>
    public StoriesQueryBuilder<T> ResolveRelations(params string[] fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        _query = _query with
        {
            ResolveRelations = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Controls second-level relation resolution.
    /// </summary>
    public StoriesQueryBuilder<T> WithResolveLevel(int level)
    {
        _query = _query with { ResolveLevel = level };

        return this;
    }
    
    /// <summary>
    /// Appends a sorting criterion to the query.
    /// </summary>
    public StoriesQueryBuilder<T> SortBy(
        string field,
        SortDirection direction = SortDirection.Ascending,
        SortValueType valueType = SortValueType.Default,
        SortNullPlacement nullPlacement = SortNullPlacement.Default)
    {
        var sort = new StorySort(field, direction, valueType, nullPlacement);

        _query = _query with
        {
            SortBy = Array.AsReadOnly([.. _query.SortBy, sort])
        };

        return this;
    }
    
    /// <summary>
    /// Appends a filter for the specified story content field.
    /// Filters are combined using logical AND.
    /// </summary>
    public StoriesQueryBuilder<T> Where(string field, FilterOperator filterOperator, params string[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var filter = new StoryFilter(field, filterOperator, Array.AsReadOnly(values.ToArray()));

        _query = _query with
        {
            Filters = Array.AsReadOnly(_query.Filters.Append(filter).ToArray())
        };

        return this;
    }
    
    /// <summary>
    /// Appends filters to the logical OR group.
    /// </summary>
    public StoriesQueryBuilder<T> WhereAny(params StoryFilter[] filters)
    {
        ArgumentNullException.ThrowIfNull(filters);

        var copies = new List<StoryFilter>(filters.Length);

        foreach (var filter in filters)
        {
            ArgumentNullException.ThrowIfNull(filter);
            ArgumentNullException.ThrowIfNull(filter.Values);

            copies.Add(filter with
            {
                Values = Array.AsReadOnly(filter.Values.ToArray())
            });
        }

        _query = _query with
        {
            AnyFilters = Array.AsReadOnly(_query.AnyFilters.Concat(copies).ToArray())
        };

        return this;
    }
    
    /// <summary>
    /// Retrieves stories by their numeric identifiers.
    /// </summary>
    public StoriesQueryBuilder<T> ByIds(params long[] ids)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Length == 0)
        {
            throw new ArgumentException("At least one story ID is required.", nameof(ids));
        }

        _query = _query with
        {
            Ids = Array.AsReadOnly(ids.ToArray()),
            Uuids = [],
            PreserveUuidOrder = false
        };

        return this;
    }

    /// <summary>
    /// Retrieves stories by their UUIDs.
    /// </summary>
    public StoriesQueryBuilder<T> ByUuids(params Guid[] uuids)
    {
        return SetUuids(uuids, false);
    }

    /// <summary>
    /// Retrieves stories by their UUIDs in the specified order.
    /// </summary>
    public StoriesQueryBuilder<T> ByUuidsOrdered(params Guid[] uuids)
    {
        return SetUuids(uuids, true);
    }
    
    /// <summary>
    /// Retrieves stories from release
    /// </summary>
    public StoriesQueryBuilder<T> FromRelease(string? releaseId)
    {
        _query = _query with { FromRelease = releaseId };

        return this;
    }

    private StoriesQueryBuilder<T> SetUuids(Guid[] uuids, bool preserveOrder)
    {
        ArgumentNullException.ThrowIfNull(uuids);

        if (uuids.Length == 0)
        {
            throw new ArgumentException("At least one story UUID is required.", nameof(uuids));
        }

        _query = _query with
        {
            Ids = [],
            Uuids = Array.AsReadOnly(uuids.ToArray()),
            PreserveUuidOrder = preserveOrder
        };

        return this;
    }
    
    /// <summary>
    /// Enables additional asset metadata resolution.
    /// </summary>
    public StoriesQueryBuilder<T> ResolveAssets(bool enabled = true)
    {
        _query = _query with { ResolveAssets = enabled };

        return this;
    }
}