using System.Globalization;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Converts multiple-story query parameters into a relative
/// Storyblok Content Delivery API request URI.
/// </summary>
internal static class StoriesQueryStringBuilder
{
    /// <summary>
    /// Builds a relative request URI for retrieving multiple stories.
    /// </summary>
    public static string Build(StoriesQuery query, string accessToken)
    {
        StoriesQueryValidator.Validate(query);

        var builder = new QueryStringBuilder(query, accessToken);

        builder.Add("starts_with", query.StartsWith);
        builder.Add("page", query.Page);
        builder.Add("per_page", query.PageSize);
        builder.Add("sort_by", string.Join(",", query.SortBy.Select(FormatSort)));

        foreach (var filter in query.Filters)
        {
            var name = $"filter_query[{filter.Field}][{FormatOperator(filter.Operator)}]";

            builder.Add(name, string.Join(",", filter.Values));
        }

        foreach (var filter in query.AnyFilters)
        {
            var name = $"filter_query[__or][][{filter.Field}][{FormatOperator(filter.Operator)}]";

            builder.Add(name, string.Join(",", filter.Values));
        }

        if (query.Ids.Count > 0)
        {
            builder.Add("by_ids", string.Join(",", query.Ids.Select(id => id.ToString(CultureInfo.InvariantCulture))));
        }

        if (query.Uuids.Count > 0)
        {
            var parameterName = query.PreserveUuidOrder ? "by_uuids_ordered" : "by_uuids";

            builder.Add(parameterName, string.Join(",", query.Uuids.Select(uuid => uuid.ToString("D"))));
        }

        return $"stories?{builder.Build()}";
    }

    private static void Add(
        List<KeyValuePair<string, string>> parameters,
        string name,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parameters.Add(new(name, value));
        }
    }
    
    private static string FormatSort(StorySort sort)
    {
        var parts = new List<string>
        {
            sort.Field,
            sort.Direction switch
            {
                SortDirection.Ascending => "asc",
                SortDirection.Descending => "desc",
                _ => throw new ArgumentOutOfRangeException(nameof(sort.Direction))
            }
        };

        switch (sort.ValueType)
        {
            case SortValueType.Integer:
                parts.Add("int");
                break;

            case SortValueType.Float:
                parts.Add("float");
                break;
        }

        switch (sort.NullPlacement)
        {
            case SortNullPlacement.First:
                parts.Add("nulls_first");
                break;

            case SortNullPlacement.Last:
                parts.Add("nulls_last");
                break;
        }

        return string.Join(":", parts);
    }
    
    private static string FormatOperator(FilterOperator filterOperator)
    {
        return filterOperator switch
        {
            FilterOperator.Is => "is",
            FilterOperator.In => "in",
            FilterOperator.NotIn => "not_in",
            FilterOperator.Like => "like",
            FilterOperator.NotLike => "not_like",
            FilterOperator.AnyInArray => "any_in_array",
            FilterOperator.AllInArray => "all_in_array",
            FilterOperator.GreaterThanDate => "gt_date",
            FilterOperator.LessThanDate => "lt_date",
            FilterOperator.GreaterThanInteger => "gt_int",
            FilterOperator.LessThanInteger => "lt_int",
            FilterOperator.GreaterThanFloat => "gt_float",
            FilterOperator.LessThanFloat => "lt_float",
            _ => throw new ArgumentOutOfRangeException(nameof(filterOperator))
        };
    }
}