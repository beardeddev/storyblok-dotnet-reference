using BlokForge.Storyblok.Queries;

namespace BlokForge.Storyblok;

/// <summary>
/// Provides fluent query construction extensions
/// for the Storyblok client.
/// </summary>
public static class StoryblokClientExtensions
{
    /// <summary>
    /// Creates a query builder for retrieving a single story.
    /// </summary>
    /// <typeparam name="T">The expected story content type.</typeparam>
    /// <param name="client">The Storyblok client.</param>
    /// <returns>A new story query builder.</returns>
    public static StoryQueryBuilder<T> Story<T>(this IStoryblokClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        return new StoryQueryBuilder<T>(client);
    }
    
    /// <summary>
    /// Creates a query builder for retrieving multiple stories.
    /// </summary>
    /// <typeparam name="T">The expected story content type.</typeparam>
    /// <param name="client">The Storyblok client.</param>
    /// <returns>A new stories query builder.</returns>
    public static StoriesQueryBuilder<T> Stories<T>(this IStoryblokClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        return new StoriesQueryBuilder<T>(client);
    }
}