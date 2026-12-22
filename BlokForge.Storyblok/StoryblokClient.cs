using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Queries;
using BlokForge.Storyblok.Resolvers;
using BlokForge.Storyblok.Serialization;

namespace BlokForge.Storyblok;

/// <summary>
/// HTTP client implementation for the Storyblok
/// Content Delivery API v2.
/// </summary>
public sealed class StoryblokClient : IStoryblokClient
{
    private readonly HttpClient _httpClient;
    private readonly StoryblokOptions _options;
    private readonly ReferenceEnricher _referenceEnricher;

    private readonly JsonSerializerOptions _serializerOptions;

    /// <summary>
    /// Initializes a new Storyblok Content Delivery API client.
    /// </summary>
    /// <param name="httpClient">HTTP transport client.</param>
    /// <param name="options">Storyblok client configuration.</param>
    public StoryblokClient(
        HttpClient httpClient,
        IOptions<StoryblokOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _referenceEnricher = new ReferenceEnricher(FetchStoriesAsync);

        _serializerOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            AllowDuplicateProperties = false
        };
        
        _serializerOptions.Converters.Add(new StoryblokDateTimeConverter());
        _serializerOptions.Converters.Add(new NullableStoryblokDateTimeConverter());
        _serializerOptions.Converters.Add(new ComponentJsonConverter(_options.Components));
    }

    /// <inheritdoc />
    public async Task<Story<T>?> GetStoryAsync<T>(
        StoryQuery query,
        CancellationToken cancellationToken = default)
    {
        var requestUri = StoryQueryStringBuilder.Build(
            query, _options.AccessToken);

        using var response = await _httpClient.GetAsync(
            requestUri,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        
        var storyResponse = await ReadResponseAsync<StoryResponse>(response, cancellationToken);
        
        if (storyResponse.Story is null)
        {
            throw new JsonException("Storyblok response must contain a 'story' object.");
        }

        if (storyResponse.Story["content"] is not JsonObject)
        {
            throw new JsonException("Storyblok story must contain a 'content' object.");
        }

        var resolutionQuery = query with
        {
            CacheVersion = storyResponse.CacheVersion > 0
                ? storyResponse.CacheVersion
                : query.CacheVersion
        };

        var references = await _referenceEnricher.EnrichReferencesAsync(
            resolutionQuery,
            storyResponse.Relations,
            storyResponse.Links,
            storyResponse.Assets,
            storyResponse.RelationUuids,
            storyResponse.LinkUuids,
            cancellationToken);

        RelationResolver.Resolve([storyResponse.Story], references.Relations, query.ResolveRelations, cancellationToken);
        LinkResolver.Resolve([storyResponse.Story], references.Links); 
        AssetResolver.Resolve([storyResponse.Story], references.Assets, query.ResolveAssets);
        
        return storyResponse.Story.Deserialize<Story<T>>(
            _serializerOptions)
            ?? throw new JsonException(
                "Unable to deserialize the Storyblok story.");
    }
    
    /// <inheritdoc />
    public async Task<StoryCollection<T>> GetStoriesAsync<T>(
        StoriesQuery query,
        CancellationToken cancellationToken = default)
    {
        var requestUri = StoriesQueryStringBuilder.Build(
            query, _options.AccessToken);

        using var response = await _httpClient.GetAsync(
            requestUri,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var storiesResponse = await ReadResponseAsync<StoriesResponse>(
            response,
            cancellationToken);

        if (storiesResponse.Stories is null)
        {
            throw new JsonException(
                "Storyblok response must contain a 'stories' array.");
        }

        var storyNodes = new List<JsonObject>(storiesResponse.Stories.Count);

        foreach (var node in storiesResponse.Stories)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (node is not JsonObject story)
            {
                throw new JsonException("Storyblok stories must be JSON objects.");
            }

            if (story["content"] is not JsonObject)
            {
                throw new JsonException("Storyblok story must contain a 'content' object.");
            }

            storyNodes.Add(story);
        }

        var resolutionQuery = query with
        {
            CacheVersion = storiesResponse.CacheVersion > 0
                ? storiesResponse.CacheVersion
                : query.CacheVersion
        };

        var references = await _referenceEnricher.EnrichReferencesAsync(
            resolutionQuery,
            storiesResponse.Relations,
            storiesResponse.Links,
            storiesResponse.Assets,
            storiesResponse.RelationUuids,
            storiesResponse.LinkUuids,
            cancellationToken);

        RelationResolver.Resolve(storyNodes, references.Relations, query.ResolveRelations, cancellationToken);
        LinkResolver.Resolve(storyNodes, references.Links);
        AssetResolver.Resolve(storyNodes, references.Assets, query.ResolveAssets);

        var stories = new List<Story<T>>(storyNodes.Count);

        foreach (var story in storyNodes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var item = story.Deserialize<Story<T>>(_serializerOptions)
                       ?? throw new JsonException("Unable to deserialize the Storyblok story.");

            stories.Add(item);
        }

        return new StoryCollection<T>
        {
            Stories = stories.AsReadOnly(),
            Total = ReadPaginationHeader(response, "total", 0),
            Page = query.Page,
            PageSize = ReadPaginationHeader(response, "per_page", 1)
        };
    }
    
    private async Task<StoriesResponse> FetchStoriesAsync(StoriesQuery query, CancellationToken cancellationToken)
    {
        var requestUri = StoriesQueryStringBuilder.Build(query, _options.AccessToken);

        using var response = await _httpClient.GetAsync(requestUri, cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await ReadResponseAsync<StoriesResponse>(response, cancellationToken);

        if (result.Stories is null)
        {
            throw new JsonException("Storyblok response must contain a 'stories' array.");
        }

        return result;
    }
    
    private async Task<TResponse> ReadResponseAsync<TResponse>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        await using var stream = await response.Content
            .ReadAsStreamAsync(cancellationToken);

        using var document = await JsonDocument.ParseAsync(
            stream,
            new JsonDocumentOptions
            {
                AllowDuplicateProperties = false
            },
            cancellationToken);
        
        ValidatePropertyNames(document.RootElement, cancellationToken);

        return document.RootElement
                   .Deserialize<TResponse>(_serializerOptions)
               ?? throw new JsonException(
                   "Storyblok returned an empty response.");
    }
    
    private static int ReadPaginationHeader(
        HttpResponseMessage response,
        string name,
        int minimum)
    {
        if (response.Headers.TryGetValues(name, out var values))
        {
            var headerValues = values.ToArray();

            if (headerValues.Length == 1 &&
                int.TryParse(
                    headerValues[0],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var value) &&
                value >= minimum)
            {
                return value;
            }
        }

        throw new InvalidDataException(
            $"Storyblok returned a missing or invalid '{name}' header.");
    }
    
    private static void ValidatePropertyNames(JsonElement element, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
            {
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var property in element.EnumerateObject())
                {
                    if (!names.Add(property.Name))
                    {
                        throw new JsonException($"Ambiguous JSON property name '{property.Name}'.");
                    }

                    ValidatePropertyNames(property.Value, cancellationToken);
                }

                break;
            }

            case JsonValueKind.Array:
            {
                foreach (var item in element.EnumerateArray())
                {
                    ValidatePropertyNames(item, cancellationToken);
                }

                break;
            }
        }
    }
}
