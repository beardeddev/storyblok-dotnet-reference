using System.Globalization;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Builds URL-encoded query strings for Storyblok
/// Content Delivery API requests.
/// </summary>
internal sealed class QueryStringBuilder
{
    private readonly List<KeyValuePair<string, string>> _parameters = [];

    /// <summary>
    /// Initializes a query string builder with common story query parameters.
    /// </summary>
    public QueryStringBuilder(StoryQueryBase query, string accessToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        Add("token", accessToken);

        Add("version", query.Version switch
        {
            StoryVersion.Published => "published",
            StoryVersion.Draft => "draft",
            _ => throw new ArgumentOutOfRangeException(nameof(query.Version))
        });

        Add("content_type", query.ContentType);
        Add("language", query.Language);
        Add("fallback_lang", query.FallbackLanguage);
        Add("cv", query.CacheVersion);
        Add("from_release", query.FromRelease);

        Add("resolve_links", query.ResolveLinks switch
        {
            LinkResolution.None => null,
            LinkResolution.Url => "url",
            LinkResolution.Link => "link",
            LinkResolution.Story => "story",
            _ => throw new ArgumentOutOfRangeException(nameof(query.ResolveLinks))
        });

        Add("resolve_links_level", query.ResolveLinksLevel);
        Add("resolve_links_in_relations", query.ResolveLinksInRelations);
        Add("resolve_relations", query.ResolveRelations);
        Add("resolve_level", query.ResolveLevel);
        Add("resolve_assets", query.ResolveAssets);
    }

    /// <summary>
    /// Adds a non-empty string parameter.
    /// </summary>
    public void Add(string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            _parameters.Add(new(name, value));
        }
    }

    /// <summary>
    /// Adds a numeric parameter using invariant culture.
    /// </summary>
    public void Add(string name, long? value)
    {
        if (value.HasValue)
        {
            Add(name, value.Value.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// Adds an enabled boolean parameter as 1.
    /// </summary>
    public void Add(string name, bool value)
    {
        if (value)
        {
            Add(name, "1");
        }
    }

    /// <summary>
    /// Adds a collection of values as a comma-separated parameter.
    /// </summary>
    public void Add(string name, IReadOnlyList<string> values)
    {
        if (values.Count > 0)
        {
            Add(name, string.Join(",", values));
        }
    }

    /// <summary>
    /// Builds the URL-encoded query string.
    /// </summary>
    public string Build()
    {
        return string.Join("&", _parameters.Select(parameter =>
            $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"));
    }
}