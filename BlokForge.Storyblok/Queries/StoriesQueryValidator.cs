namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Validates query parameters for retrieving multiple stories.
/// </summary>
internal static class StoriesQueryValidator
{
    /// <summary>
    /// Validates the specified stories query.
    /// </summary>
    public static void Validate(StoriesQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateSorting(query.SortBy);
        ValidateFilters(query.Filters);
        ValidateFilters(query.AnyFilters, requireUniqueKeys: false);
        ValidateIdentifiers(query);

        if (!Enum.IsDefined(query.Version))
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Version),
                query.Version,
                "Unsupported story version.");
        }

        if (query.Page < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Page),
                query.Page,
                "Page must be greater than zero.");
        }

        if (query.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.PageSize),
                query.PageSize,
                "Page size must be between 1 and 100.");
        }
        
        QueryValidation.ValidateResolution(
            query.ResolveLinks,
            query.ResolveLinksLevel,
            query.ResolveLevel,
            query.ResolveRelations,
            query.ResolveLinksInRelations,
            nameof(query));
    }
    
    private static void ValidateSorting(IReadOnlyList<StorySort> sorting)
    {
        ArgumentNullException.ThrowIfNull(sorting);

        foreach (var sort in sorting)
        {
            ArgumentNullException.ThrowIfNull(sort);
            ArgumentException.ThrowIfNullOrWhiteSpace(sort.Field);

            if (sort.Field.Contains(':') ||
                sort.Field.Contains(',') ||
                sort.Field.Any(char.IsControl))
            {
                throw new ArgumentException("Invalid sorting field.", nameof(sorting));
            }

            if (!Enum.IsDefined(sort.Direction) ||
                !Enum.IsDefined(sort.ValueType) ||
                !Enum.IsDefined(sort.NullPlacement))
            {
                throw new ArgumentException("Invalid sorting options.", nameof(sorting));
            }
        }
    }
    
    private static void ValidateFilters(IReadOnlyList<StoryFilter> filters, bool requireUniqueKeys = true)
    {
        ArgumentNullException.ThrowIfNull(filters);

        var keys = new HashSet<(string Field, FilterOperator Operator)>();

        foreach (var filter in filters)
        {
            ArgumentNullException.ThrowIfNull(filter);
            ArgumentException.ThrowIfNullOrWhiteSpace(filter.Field);
            ArgumentNullException.ThrowIfNull(filter.Values);

            if (filter.Field.Contains('[') ||
                filter.Field.Contains(']') ||
                filter.Field.Any(char.IsControl) ||
                filter.Field == "__or")
            {
                throw new ArgumentException("Invalid filter field.", nameof(filters));
            }

            if (!Enum.IsDefined(filter.Operator))
            {
                throw new ArgumentException("Invalid filter operator.", nameof(filters));
            }

            if (filter.Values.Count == 0 ||
                filter.Values.Any(value => string.IsNullOrWhiteSpace(value) || value.Contains(',')))
            {
                throw new ArgumentException("Filter values must be non-empty individual values.", nameof(filters));
            }

            if (requireUniqueKeys && !keys.Add((filter.Field, filter.Operator)))
            {
                throw new ArgumentException("Duplicate filter field and operator.", nameof(filters));
            }

            if (filter.Operator == FilterOperator.Is)
            {
                if (filter.Values.Count != 1 ||
                    filter.Values[0] is not (
                        "empty" or "not_empty" or
                        "empty_array" or "not_empty_array" or
                        "true" or "false" or
                        "null" or "not_null"))
                {
                    throw new ArgumentException("Invalid value for the 'is' filter operator.", nameof(filters));
                }
            }

            if (filter.Operator is
                FilterOperator.GreaterThanDate or FilterOperator.LessThanDate or
                FilterOperator.GreaterThanInteger or FilterOperator.LessThanInteger or
                FilterOperator.GreaterThanFloat or FilterOperator.LessThanFloat)
            {
                if (filter.Values.Count != 1)
                {
                    throw new ArgumentException("Comparison filters require exactly one value.", nameof(filters));
                }
            }
        }
    }
    
    private static void ValidateIdentifiers(StoriesQuery query)
    {
        ArgumentNullException.ThrowIfNull(query.Ids);
        ArgumentNullException.ThrowIfNull(query.Uuids);

        if (query.Ids.Any(id => id <= 0))
        {
            throw new ArgumentException("Story IDs must be positive integers.", nameof(query));
        }

        if (query.Uuids.Any(uuid => uuid == Guid.Empty))
        {
            throw new ArgumentException("Story UUIDs must be non-empty.", nameof(query));
        }

        if (query.Ids.Count > 0 && query.Uuids.Count > 0)
        {
            throw new ArgumentException("ID and UUID lookup cannot be combined.", nameof(query));
        }

        if (query.PreserveUuidOrder && query.Uuids.Count == 0)
        {
            throw new ArgumentException("Preserving UUID order requires UUIDs.", nameof(query));
        }

        if (query.PreserveUuidOrder && query.SortBy.Count > 0)
        {
            throw new ArgumentException("Ordered UUID lookup cannot be combined with sorting.", nameof(query));
        }
    }
}