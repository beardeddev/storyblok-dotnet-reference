using System.Globalization;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Converts single-story query parameters into a relative
/// Storyblok Content Delivery API request URI.
/// </summary>
internal static class StoryQueryStringBuilder
{
    public static string Build(StoryQuery query, string accessToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.Identifier);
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

        if (query.FindBy == StoryFindBy.Uuid)
        {
            Add(parameters, "find_by", "uuid");
        }

        Add(parameters, "resolve_links", query.ResolveLinks switch
        {
            LinkResolution.None => null,
            LinkResolution.Url => "url",
            LinkResolution.Link => "link",
            LinkResolution.Story => "story",
            _ => throw new ArgumentOutOfRangeException(
                nameof(query.ResolveLinks))
        });

        Add(parameters, "resolve_links_level", query.ResolveLinksLevel);
        Add(parameters, "resolve_links_in_relations", query.ResolveLinksInRelations);
        Add(parameters, "resolve_relations", query.ResolveRelations);
        Add(parameters, "resolve_level", query.ResolveLevel);
        Add(parameters, "resolve_assets", query.ResolveAssets);
        Add(parameters, "from_release", query.FromRelease);
        Add(parameters, "content_type", query.ContentType);
        Add(parameters, "cv", query.CacheVersion);
        Add(parameters, "language", query.Language);
        Add(parameters, "fallback_lang", query.FallbackLanguage);
        Add(parameters, "excluding_fields", query.ExcludingFields);
        Add(parameters, "including_fields", query.IncludingFields);
        Add(parameters, "excluding_story_fields", query.ExcludingStoryFields);
        Add(parameters, "resolve_experiment_variants", query.ResolveExperimentVariants);
        Add(parameters, "with_taxonomy_terms", query.WithTaxonomyTerms);

        var identifier = string.Join("/",
            query.Identifier.Split('/').Select(Uri.EscapeDataString));

        var queryString = string.Join("&",
            parameters.Select(parameter =>
                $"{Uri.EscapeDataString(parameter.Key)}=" +
                $"{Uri.EscapeDataString(parameter.Value)}"));

        return $"stories/{identifier}?{queryString}";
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

    private static void Add(
        List<KeyValuePair<string, string>> parameters,
        string name,
        bool value)
    {
        if (value)
        {
            Add(parameters, name, "1");
        }
    }

    private static void Add(
        List<KeyValuePair<string, string>> parameters,
        string name,
        IReadOnlyList<string> values)
    {
        if (values.Count > 0)
        {
            Add(parameters, name, string.Join(",", values));
        }
    }
}