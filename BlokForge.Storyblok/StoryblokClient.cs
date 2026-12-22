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

        _serializerOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            AllowDuplicateProperties = false
        };
        
        _serializerOptions.Converters.Add(
            new ComponentJsonConverter(_options.Components));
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

        await using var stream = await response.Content
            .ReadAsStreamAsync(cancellationToken);
        
        using var document = await JsonDocument.ParseAsync(
            stream,
            new JsonDocumentOptions
            {
                AllowDuplicateProperties = false
            },
            cancellationToken);

        var storyResponse = document.RootElement
            .Deserialize<StoryResponse>(_serializerOptions);

        if (storyResponse is null)
        {
            throw new JsonException(
                "Storyblok returned an empty response.");
        }

        if (storyResponse.Story is null)
        {
            throw new JsonException("Storyblok response must contain a 'story' object.");
        }

        if (storyResponse.Story["content"] is not JsonObject)
        {
            throw new JsonException("Storyblok story must contain a 'content' object.");
        }

        RelationResolver.Resolve(
            storyResponse,
            query.ResolveRelations);

        LinkResolver.Resolve(storyResponse);

        return storyResponse.Story.Deserialize<Story<T>>(
            _serializerOptions)
            ?? throw new JsonException(
                "Unable to deserialize the Storyblok story.");
    }
}
