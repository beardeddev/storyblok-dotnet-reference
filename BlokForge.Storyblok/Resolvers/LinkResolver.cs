using System.Text.Json.Nodes;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Resolvers;

/// <summary>
/// Resolves internal story links using the link destinations
/// returned by the Storyblok Content Delivery API v2.
/// </summary>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/concepts/fields">
/// Storyblok Fields</see> for link field structure and resolution.
/// </remarks>
internal static class LinkResolver
{
    /// <summary>
    /// Populates resolved URLs in internal story link fields,
    /// including links within previously resolved relations.
    /// </summary>
    public static void Resolve(StoryResponse response)
    {
        Resolve([response.Story], response.Links);
    }

    /// <summary>
    /// Populates resolved URLs in internal story link fields,
    /// including links within previously resolved relations.
    /// </summary>
    /// <param name="stories"></param>
    /// <param name="links"></param>
    public static void Resolve(IReadOnlyList<JsonObject> stories, JsonArray? links)
    {
        if (stories.Count == 0)
        {
            return;
        }

        var linkIndex = BuildLinkIndex(links);

        foreach (var story in stories)
        {
            ResolveNode(story["content"], linkIndex);
        }
    }

    private static Dictionary<Guid, JsonObject> BuildLinkIndex(
        JsonArray? links)
    {
        var index = new Dictionary<Guid, JsonObject>();

        if (links is null)
        {
            return index;
        }

        foreach (var link in links.OfType<JsonObject>())
        {
            if (TryGetUuid(link["uuid"], out var uuid))
            {
                index[uuid] = link;
            }
        }

        return index;
    }

    private static void ResolveNode(
        JsonNode? node,
        IReadOnlyDictionary<Guid, JsonObject> links)
    {
        switch (node)
        {
            case JsonObject obj:
            {
                if (IsStoryLink(obj))
                {
                    ResolveLink(obj, links);
                    return;
                }

                foreach (var property in obj)
                {
                    ResolveNode(property.Value, links);
                }

                break;
            }

            case JsonArray array:
            {
                foreach (var item in array)
                {
                    ResolveNode(item, links);
                }

                break;
            }
        }
    }

    private static bool IsStoryLink(JsonObject obj)
    {
        var fieldType = GetString(obj["fieldtype"]);
        var linkType = GetString(obj["linktype"]);

        return linkType == "story" &&
               fieldType is null or "multilink";
    }

    private static void ResolveLink(
        JsonObject link,
        IReadOnlyDictionary<Guid, JsonObject> links)
    {
        link.Remove("resolved_url");

        if (!TryGetUuid(link["id"], out var uuid) ||
            !links.TryGetValue(uuid, out var destination))
        {
            return;
        }

        var url = GetDestinationUrl(destination);

        if (!string.IsNullOrWhiteSpace(url))
        {
            link["resolved_url"] = url;
        }
    }

    private static string? GetDestinationUrl(JsonObject destination)
    {
        return GetNonEmptyString(destination["url"])
            ?? GetNonEmptyString(destination["real_path"])
            ?? GetNonEmptyString(destination["path"])
            ?? GetNonEmptyString(destination["full_slug"]);
    }

    private static string? GetString(JsonNode? node)
    {
        return node is JsonValue value &&
               value.TryGetValue<string>(out var text)
                ? text
                : null;
    }

    private static string? GetNonEmptyString(JsonNode? node)
    {
        var value = GetString(node);

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static bool TryGetUuid(JsonNode? node, out Guid uuid)
    {
        return Guid.TryParse(GetString(node), out uuid);
    }
}