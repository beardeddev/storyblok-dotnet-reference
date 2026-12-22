using System.Text.Json.Nodes;

namespace BlokForge.Storyblok.Resolvers;

/// <summary>
/// Resolves additional metadata for Storyblok asset fields.
/// </summary>
internal static class AssetResolver
{
    public static void Resolve(IReadOnlyList<JsonObject> stories, JsonArray? assets, bool enabled)
    {
        if (!enabled || assets is null || assets.Count == 0)
        {
            return;
        }

        var index = BuildAssetIndex(assets);

        foreach (var story in stories)
        {
            ResolveNode(story["content"], index);
        }
    }

    private static Dictionary<long, JsonObject> BuildAssetIndex(JsonArray assets)
    {
        var index = new Dictionary<long, JsonObject>();

        foreach (var asset in assets.OfType<JsonObject>())
        {
            if (TryGetId(asset["id"], out var id))
            {
                index.TryAdd(id, asset);
            }
        }

        return index;
    }

    private static void ResolveNode(JsonNode? node, IReadOnlyDictionary<long, JsonObject> assets)
    {
        switch (node)
        {
            case JsonObject obj:
            {
                if (IsAsset(obj))
                {
                    ResolveAsset(obj, assets);
                    return;
                }

                foreach (var property in obj)
                {
                    ResolveNode(property.Value, assets);
                }

                break;
            }

            case JsonArray array:
            {
                foreach (var item in array)
                {
                    ResolveNode(item, assets);
                }

                break;
            }
        }
    }

    private static bool IsAsset(JsonObject obj)
    {
        return obj["fieldtype"] is JsonValue value
            && value.TryGetValue<string>(out var fieldType)
            && string.Equals(fieldType, "asset", StringComparison.OrdinalIgnoreCase);
    }

    private static void ResolveAsset(JsonObject asset, IReadOnlyDictionary<long, JsonObject> assets)
    {
        if (asset["is_external_url"] is JsonValue external
            && external.TryGetValue<bool>(out var isExternal)
            && isExternal)
        {
            return;
        }

        if (!TryGetId(asset["id"], out var id)
            || !assets.TryGetValue(id, out var resolved)
            || resolved["meta_data"] is not JsonObject resolvedMetadata)
        {
            return;
        }

        if (asset["meta_data"] is null)
        {
            asset["meta_data"] = resolvedMetadata.DeepClone();
            return;
        }

        if (asset["meta_data"] is not JsonObject metadata)
        {
            return;
        }

        foreach (var property in resolvedMetadata)
        {
            if (!metadata.ContainsKey(property.Key))
            {
                metadata[property.Key] = property.Value?.DeepClone();
            }
        }
    }

    private static bool TryGetId(JsonNode? node, out long id)
    {
        id = default;

        return node is JsonValue value
            && value.TryGetValue<long>(out id)
            && id > 0;
    }
}