using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Queries;

namespace BlokForge.Storyblok;

/// <summary>
/// Provides access to the Storyblok Content Delivery API v2.
/// </summary>
public interface IStoryblokClient
{
    /// <summary>
    /// Retrieves a single story using the specified query parameters.
    /// </summary>
    /// <typeparam name="T">The expected story content type.</typeparam>
    /// <param name="query">The story query parameters.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The requested story, or null if not found.</returns>
    Task<Story<T>?> GetStoryAsync<T>(
        StoryQuery query,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Retrieves a paginated collection of stories using the
    /// specified query parameters.
    /// </summary>
    /// <typeparam name="T">The expected story content type.</typeparam>
    /// <param name="query">The stories query parameters.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>A collection of stories with pagination metadata.</returns>
    Task<StoryCollection<T>> GetStoriesAsync<T>(
        StoriesQuery query,
        CancellationToken cancellationToken = default);
}
