using System.Text.Json;
using System.Text.Json.Nodes;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Resolvers;

/// <summary>
/// Resolves story references within content using the relations
/// returned by the Storyblok Content Delivery API v2.
/// </summary>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/concepts/references">
/// Storyblok References</see> for details about relation fields.
/// </remarks>
internal static class RelationResolver
{
    public static void Resolve(StoryResponse response, IReadOnlyList<string> fields)
    {
        Resolve([response.Story], response.Relations, fields);
    }

    public static void Resolve(IReadOnlyList<JsonObject> stories, JsonArray? relations, IReadOnlyList<string> fields)
    {
        if (fields.Count == 0 || stories.Count == 0)
        {
            return;
        }

        var relationIndex = BuildRelationIndex(relations);
        var relationFields = fields.ToHashSet(StringComparer.Ordinal);

        foreach (var story in stories)
        {
            var visited = new HashSet<Guid>();

            if (TryGetUuid(story["uuid"], out var storyUuid))
            {
                visited.Add(storyUuid);
            }

            ResolveNode(story["content"], relationIndex, relationFields, visited);
        }
    }

    private static Dictionary<Guid, JsonObject> BuildRelationIndex(
        JsonArray? relations)
    {
        var index = new Dictionary<Guid, JsonObject>();

        if (relations is null)
        {
            return index;
        }

        foreach (var relation in relations.OfType<JsonObject>())
        {
            if (TryGetUuid(relation["uuid"], out var uuid) &&
                relation["content"] is JsonObject content)
            {
                index[uuid] = content;
            }
        }

        return index;
    }

    private static void ResolveNode(
        JsonNode? node,
        IReadOnlyDictionary<Guid, JsonObject> relations,
        IReadOnlySet<string> fields,
        HashSet<Guid> visited)
    {
        switch (node)
        {
            case JsonObject obj:
            {
                var component = GetComponentName(obj);

                foreach (var property in obj.ToArray())
                {
                    var field = $"{component}.{property.Key}";

                    if (component is not null && fields.Contains(field))
                    {
                        ResolveField(
                            obj,
                            property.Key,
                            relations,
                            fields,
                            visited);
                    }
                    else
                    {
                        ResolveNode(
                            property.Value,
                            relations,
                            fields,
                            visited);
                    }
                }

                break;
            }

            case JsonArray array:
            {
                foreach (var item in array)
                {
                    ResolveNode(item, relations, fields, visited);
                }

                break;
            }
        }
    }

    private static void ResolveField(
        JsonObject parent,
        string propertyName,
        IReadOnlyDictionary<Guid, JsonObject> relations,
        IReadOnlySet<string> fields,
        HashSet<Guid> visited)
    {
        var value = parent[propertyName];

        if (value is JsonArray array)
        {
            for (var i = 0; i < array.Count; i++)
            {
                var reference = array[i];
                var resolved = ResolveReference(
                    reference,
                    relations,
                    fields,
                    visited);

                if (!ReferenceEquals(reference, resolved))
                {
                    array[i] = resolved;
                }
            }
        }
        else
        {
            var resolved = ResolveReference(
                value,
                relations,
                fields,
                visited);

            if (!ReferenceEquals(value, resolved))
            {
                parent[propertyName] = resolved;
            }
        }
    }

    private static JsonNode? ResolveReference(
        JsonNode? reference,
        IReadOnlyDictionary<Guid, JsonObject> relations,
        IReadOnlySet<string> fields,
        HashSet<Guid> visited)
    {
        if (reference is JsonObject materialized)
        {
            ResolveNode(materialized, relations, fields, visited);
            return materialized;
        }

        if (!TryGetUuid(reference, out var uuid) ||
            !relations.TryGetValue(uuid, out var content) ||
            !visited.Add(uuid))
        {
            return null;
        }

        try
        {
            var resolved = content.DeepClone();

            ResolveNode(resolved, relations, fields, visited);

            return resolved;
        }
        finally
        {
            visited.Remove(uuid);
        }
    }

    private static bool TryGetUuid(JsonNode? node, out Guid uuid)
    {
        uuid = Guid.Empty;

        return node is JsonValue value &&
               value.TryGetValue<string>(out var text) &&
               Guid.TryParse(text, out uuid);
    }
    
    private static string? GetComponentName(JsonObject obj)
    {
        var node = obj["component"];

        if (node is null)
        {
            return null;
        }

        if (node is JsonValue value &&
            value.TryGetValue<string>(out var name))
        {
            return name;
        }

        throw new JsonException("The component discriminator must be a string.");
    }
}
