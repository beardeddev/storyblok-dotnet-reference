namespace BlokForge.Storyblok.Models;

/// <summary>
/// Represents a paginated collection of stories
/// with strongly typed content.
/// </summary>
/// <typeparam name="T">The story content type.</typeparam>
public sealed class StoryCollection<T>
{
    /// <summary>
    /// Stories returned for the requested page.
    /// </summary>
    public required IReadOnlyList<Story<T>> Stories { get; init; }

    /// <summary>
    /// Total number of stories matching the query across all pages.
    /// </summary>
    public required int Total { get; init; }

    /// <summary>
    /// Current page number, starting at 1.
    /// </summary>
    public required int Page { get; init; }

    /// <summary>
    /// Number of stories requested per page.
    /// </summary>
    public required int PageSize { get; init; }
}