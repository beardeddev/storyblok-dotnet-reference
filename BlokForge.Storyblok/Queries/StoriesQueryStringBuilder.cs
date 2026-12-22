using System.Globalization;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Converts multiple-story query parameters into a relative
/// Storyblok Content Delivery API request URI.
/// </summary>
internal static class StoriesQueryStringBuilder
{
    public static string Build(StoriesQuery query, string accessToken)
    {
        StoriesQueryValidator.Validate(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        var parameters = new List<KeyValuePair<string, string>>();

        Add(parameters, "token", accessToken);

        Add(parameters, "version", query.Version switch
        {
            StoryVersion.Published => "published",
            StoryVersion.Draft => "draft",
            _ => throw new ArgumentOutOfRangeException(
                nameof(query.Version))
        });

        Add(parameters, "content_type", query.ContentType);
        Add(parameters, "starts_with", query.StartsWith);
        Add(parameters, "language", query.Language);
        Add(parameters, "fallback_lang", query.FallbackLanguage);
        Add(parameters, "cv", query.CacheVersion);
        Add(parameters, "page", query.Page);
        Add(parameters, "per_page", query.PageSize);
        
        // relations and links
        Add(parameters, "resolve_links", query.ResolveLinks switch
        {
            LinkResolution.None => null,
            LinkResolution.Url => "url",
            LinkResolution.Link => "link",
            LinkResolution.Story => "story",
            _ => throw new ArgumentOutOfRangeException(nameof(query.ResolveLinks))
        });

        Add(parameters, "resolve_links_level", query.ResolveLinksLevel);
        Add(parameters, "resolve_links_in_relations", query.ResolveLinksInRelations);
        Add(parameters, "resolve_relations", query.ResolveRelations);
        Add(parameters, "resolve_level", query.ResolveLevel);
        Add(parameters, "from_release", query.FromRelease);
        Add(parameters, "resolve_assets", query.ResolveAssets);
        Add(parameters, "sort_by", string.Join(",", query.SortBy.Select(FormatSort)));
        
        foreach (var filter in query.Filters)
        {
            var name = $"filter_query[{filter.Field}][{FormatOperator(filter.Operator)}]";

            Add(parameters, name, string.Join(",", filter.Values));
        }
        
        foreach (var filter in query.AnyFilters)
        {
            var name = $"filter_query[__or][][{filter.Field}][{FormatOperator(filter.Operator)}]";

            Add(parameters, name, string.Join(",", filter.Values));
        }
        
        if (query.Ids.Count > 0)
        {
            Add(parameters, "by_ids", string.Join(",",
                query.Ids.Select(id => id.ToString(CultureInfo.InvariantCulture))));
        }

        if (query.Uuids.Count > 0)
        {
            var parameterName = query.PreserveUuidOrder ? "by_uuids_ordered" : "by_uuids";

            Add(parameters, parameterName, string.Join(",",
                query.Uuids.Select(uuid => uuid.ToString("D"))));
        }
        
        var queryString = string.Join("&",
            parameters.Select(parameter =>
                $"{Uri.EscapeDataString(parameter.Key)}=" +
                $"{Uri.EscapeDataString(parameter.Value)}"));

        return $"stories?{queryString}";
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

    private static void Add(
        List<KeyValuePair<string, string>> parameters,
        string name,
        long? value)
    {
        if (value.HasValue)
        {
            Add(parameters, name,
                value.Value.ToString(CultureInfo.InvariantCulture));
        }
    }
    
    private static void Add(List<KeyValuePair<string, string>> parameters, string name, bool value)
    {
        if (value)
        {
            Add(parameters, name, "1");
        }
    }

    private static void Add(List<KeyValuePair<string, string>> parameters, string name, IReadOnlyList<string> values)
    {
        if (values.Count > 0)
        {
            Add(parameters, name, string.Join(",", values));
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