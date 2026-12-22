using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Provides a fluent interface for constructing and executing
/// multiple-story queries.
/// </summary>
/// <typeparam name="T">The expected story content type.</typeparam>
public sealed class StoriesQueryBuilder<T> : StoryQueryBuilderBase<StoriesQuery, StoriesQueryBuilder<T>>
{
    internal StoriesQueryBuilder(IStoryblokClient client)
        : base(client, new StoriesQuery())
    {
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
}