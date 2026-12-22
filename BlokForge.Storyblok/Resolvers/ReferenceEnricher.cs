using System.Text.Json;
using System.Text.Json.Nodes;
using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Queries;

namespace BlokForge.Storyblok.Resolvers;

/// <summary>
/// Retrieves additional stories required for overflow
/// relation and link resolution.
/// </summary>
internal sealed class ReferenceEnricher
{
    private readonly Func<StoriesQuery, CancellationToken, Task<StoriesResponse>> _fetchStoriesAsync;

    public ReferenceEnricher(Func<StoriesQuery, CancellationToken, Task<StoriesResponse>> fetchStoriesAsync)
    {
        ArgumentNullException.ThrowIfNull(fetchStoriesAsync);

        _fetchStoriesAsync = fetchStoriesAsync;
    }
    
    public async Task<(JsonArray? Relations, JsonArray? Links, JsonArray? Assets)> EnrichReferencesAsync(
        StoryQueryBase query,
        JsonArray? relations,
        JsonArray? links,
        JsonArray? assets,
        IReadOnlyList<Guid>? relationUuids,
        IReadOnlyList<Guid>? linkUuids,
        CancellationToken cancellationToken)
    {
        var references = await EnrichRelationsAsync(query, relations, links, assets, relationUuids, cancellationToken);

        var pendingLinkUuids = (linkUuids ?? []).Concat(references.LinkUuids);

        var enrichedLinks = await EnrichLinksAsync(query, references.Links, pendingLinkUuids, cancellationToken);

        return (references.Relations, enrichedLinks, references.Assets);
    }

    private async Task<(JsonArray? Relations, JsonArray? Links, JsonArray? Assets, IReadOnlyList<Guid> LinkUuids)> EnrichRelationsAsync(
        StoryQueryBase query,
        JsonArray? relations,
        JsonArray? links,
        JsonArray? assets,
        IReadOnlyList<Guid>? relationUuids,
        CancellationToken cancellationToken)
    {
        if (query.ResolveRelations.Count == 0 || relationUuids is not { Count: > 0 })
        {
            return (relations, links, assets, []);
        }

        var completedRelations = relations?.DeepClone().AsArray() ?? [];
        var completedLinks = links?.DeepClone().AsArray() ?? [];
        var enrichedAssets = query.ResolveAssets ? assets?.DeepClone().AsArray() : assets;

        var existingUuids = new HashSet<Guid>();
        var requestedUuids = new HashSet<Guid>();
        var linkUuids = new HashSet<Guid>();

        foreach (var relation in completedRelations.OfType<JsonObject>())
        {
            if (TryGetStoryUuid(relation, out var uuid) &&
                relation["content"] is JsonObject)
            {
                existingUuids.Add(uuid);
            }
        }

        IReadOnlyList<Guid> pendingUuids = relationUuids;

        for (var pass = 0; pass < 2; pass++)
        {
            var missingUuids = pendingUuids
                .Where(uuid => uuid != Guid.Empty &&
                               !existingUuids.Contains(uuid) &&
                               !requestedUuids.Contains(uuid))
                .Distinct()
                .ToArray();

            if (missingUuids.Length == 0)
            {
                break;
            }

            var nestedRelationUuids = new HashSet<Guid>();
            var resolveNestedRelations = pass == 0;
            var resolveLinks = pass == 0 && query.ResolveLinksInRelations;

            foreach (var candidates in missingUuids.Chunk(50))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var batch = candidates
                    .Where(uuid => !existingUuids.Contains(uuid))
                    .ToArray();

                if (batch.Length == 0)
                {
                    continue;
                }

                requestedUuids.UnionWith(batch);

                var batchQuery = new StoriesQuery
                {
                    Version = query.Version,
                    Language = query.Language,
                    FallbackLanguage = query.FallbackLanguage,
                    CacheVersion = query.CacheVersion,
                    FromRelease = query.FromRelease,
                    Uuids = batch,
                    PageSize = batch.Length,
                    ResolveRelations = resolveNestedRelations ? query.ResolveRelations : [],
                    ResolveLevel = resolveNestedRelations ? query.ResolveLevel : null,
                    ResolveLinks = resolveLinks ? query.ResolveLinks : LinkResolution.None,
                    ResolveLinksLevel = resolveLinks ? query.ResolveLinksLevel : null,
                    ResolveAssets = query.ResolveAssets
                };

                var result = await _fetchStoriesAsync(batchQuery, cancellationToken);
                var batchUuids = batch.ToHashSet();

                foreach (var node in result.Stories)
                {
                    if (node is not JsonObject story ||
                        story["content"] is not JsonObject ||
                        !TryGetStoryUuid(story, out var uuid))
                    {
                        throw new JsonException("Invalid related story returned by Storyblok.");
                    }

                    if (!batchUuids.Contains(uuid))
                    {
                        throw new JsonException("Storyblok returned an unexpected related story.");
                    }

                    if (existingUuids.Add(uuid))
                    {
                        completedRelations.Add(story.DeepClone());
                    }
                }

                if (resolveNestedRelations && result.Relations is not null)
                {
                    foreach (var relation in result.Relations.OfType<JsonObject>())
                    {
                        if (TryGetStoryUuid(relation, out var uuid) &&
                            relation["content"] is JsonObject &&
                            existingUuids.Add(uuid))
                        {
                            completedRelations.Add(relation.DeepClone());
                        }
                    }
                }

                if (resolveNestedRelations && result.RelationUuids is not null)
                {
                    nestedRelationUuids.UnionWith(result.RelationUuids);
                }

                if (resolveLinks && result.Links is not null)
                {
                    foreach (var link in result.Links)
                    {
                        completedLinks.Add(link?.DeepClone());
                    }
                }

                if (resolveLinks && result.LinkUuids is not null)
                {
                    linkUuids.UnionWith(result.LinkUuids);
                }

                if (query.ResolveAssets && result.Assets is not null)
                {
                    enrichedAssets ??= [];

                    foreach (var asset in result.Assets)
                    {
                        enrichedAssets.Add(asset?.DeepClone());
                    }
                }
            }

            pendingUuids = nestedRelationUuids.ToArray();
        }

        return (completedRelations, completedLinks, enrichedAssets, [.. linkUuids]);
    }
    
    private async Task<JsonArray?> EnrichLinksAsync(
        StoryQueryBase query, 
        JsonArray? links,
        IEnumerable<Guid> linkUuids,
        CancellationToken cancellationToken)
    {
        if (query.ResolveLinks == LinkResolution.None)
        {
            return links;
        }

        var existingUuids = new HashSet<Guid>();

        if (links is not null)
        {
            foreach (var link in links.OfType<JsonObject>())
            {
                if (TryGetStoryUuid(link, out var uuid))
                {
                    existingUuids.Add(uuid);
                }
            }
        }

        var missingUuids = linkUuids
            .Where(uuid => uuid != Guid.Empty && !existingUuids.Contains(uuid))
            .Distinct()
            .ToArray();

        if (missingUuids.Length == 0)
        {
            return links;
        }

        var completedLinks = links?.DeepClone().AsArray() ?? new JsonArray();

        foreach (var batch in missingUuids.Chunk(50))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var batchQuery = new StoriesQuery
            {
                Version = query.Version,
                Language = query.Language,
                FallbackLanguage = query.FallbackLanguage,
                CacheVersion = query.CacheVersion,
                FromRelease = query.FromRelease,
                Uuids = batch,
                PageSize = batch.Length
            };

            var result = await _fetchStoriesAsync(batchQuery, cancellationToken);
            var requestedUuids = batch.ToHashSet();

            foreach (var node in result.Stories)
            {
                if (node is not JsonObject story ||
                    story["content"] is not JsonObject ||
                    !TryGetStoryUuid(story, out var uuid))
                {
                    throw new JsonException("Invalid linked story returned by Storyblok.");
                }

                if (!requestedUuids.Contains(uuid))
                {
                    throw new JsonException("Storyblok returned an unexpected linked story.");
                }

                if (existingUuids.Add(uuid))
                {
                    completedLinks.Add(story.DeepClone());
                }
            }
        }

        return completedLinks;
    }
    
    private static bool TryGetStoryUuid(JsonObject story, out Guid uuid)
    {
        uuid = Guid.Empty;

        return story["uuid"] is JsonValue value &&
               value.TryGetValue<string>(out var text) &&
               Guid.TryParse(text, out uuid) &&
               uuid != Guid.Empty;
    }
}