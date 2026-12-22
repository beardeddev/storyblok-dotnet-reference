using System.Text.Json.Serialization;

namespace BlokForge.Storyblok.Models;

/// <summary>
/// Represents a Storyblok multilink content field.
/// </summary>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/concepts/fields">
/// Storyblok Fields</see> for the supported link field structure.
/// </remarks>
public sealed class Multilink
{
    /// <summary>
    /// Identifier of the linked story or asset.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Type of link, such as story, url, email or asset.
    /// </summary>
    [JsonPropertyName("linktype")]
    public string? LinkType { get; init; }

    /// <summary>
    /// URL supplied directly in the link field.
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    /// <summary>
    /// Cached destination stored by Storyblok.
    /// May become outdated when a story is moved or renamed.
    /// </summary>
    [JsonPropertyName("cached_url")]
    public string? CachedUrl { get; init; }

    /// <summary>
    /// Email address for email links.
    /// </summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>
    /// Optional fragment identifier.
    /// </summary>
    [JsonPropertyName("anchor")]
    public string? Anchor { get; init; }

    /// <summary>
    /// Optional link target.
    /// </summary>
    [JsonPropertyName("target")]
    public string? Target { get; init; }

    /// <summary>
    /// Identifies the Storyblok field type.
    /// </summary>
    [JsonPropertyName("fieldtype")]
    public string? FieldType { get; init; }

    /// <summary>
    /// Destination populated by the SDK's link resolution process.
    /// </summary>
    [JsonPropertyName("resolved_url")]
    public string? ResolvedUrl { get; init; }
    
    /// <summary>
    /// Gets the effective destination of the link.
    /// Internal story links require successful link resolution.
    /// </summary>
    [JsonIgnore]
    public string? Href => LinkType switch
    {
        "story" => GetStoryHref(),
        "email" => string.IsNullOrWhiteSpace(Email) ? null : $"mailto:{Email}",
        "url" => Url,
        "asset" => Url,
        _ => null
    };
    
    private string? GetStoryHref()
    {
        if (string.IsNullOrWhiteSpace(ResolvedUrl))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(Anchor))
        {
            return ResolvedUrl;
        }

        var anchor = Anchor.TrimStart('#');

        if (anchor.Length == 0)
        {
            return ResolvedUrl;
        }

        var fragmentIndex = ResolvedUrl.IndexOf('#');
        var destination = fragmentIndex >= 0 ? ResolvedUrl[..fragmentIndex] : ResolvedUrl;

        return $"{destination}#{Uri.EscapeDataString(anchor)}";
    }
}
