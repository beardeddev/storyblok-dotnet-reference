namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Represents the query parameters for retrieving multiple stories
/// through the Storyblok Content Delivery API v2.
/// </summary>
/// <remarks>
/// Endpoint: GET /v2/cdn/stories.
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-multiple-stories">
/// Retrieve Multiple Stories</see> for the official API documentation.
/// </remarks>
public sealed record StoriesQuery : StoryQueryBase
{
    /// <summary>
    /// Filters stories by their full slug prefix.
    /// API parameter: starts_with.
    /// </summary>
    public string? StartsWith { get; init; }

    /// <summary>
    /// Specifies the page number to retrieve, starting at 1.
    /// API parameter: page.
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// Specifies the number of stories per page.
    /// API parameter: per_page.
    /// </summary>
    public int PageSize { get; init; } = 25;

    /// <summary>
    /// Specifies ordered sorting criteria for the returned stories.
    /// API parameter: sort_by.
    /// </summary>
    public IReadOnlyList<StorySort> SortBy { get; init; } = [];

    /// <summary>
    /// Specifies filters applied to story content fields.
    /// API parameter: filter_query.
    /// </summary>
    public IReadOnlyList<StoryFilter> Filters { get; init; } = [];

    /// <summary>
    /// Specifies filters combined using logical OR.
    /// API parameter: filter_query[__or].
    /// </summary>
    public IReadOnlyList<StoryFilter> AnyFilters { get; init; } = [];

    /// <summary>
    /// Retrieves stories by their numeric identifiers.
    /// API parameter: by_ids.
    /// </summary>
    public IReadOnlyList<long> Ids { get; init; } = [];

    /// <summary>
    /// Retrieves stories by their UUIDs.
    /// API parameter: by_uuids or by_uuids_ordered.
    /// </summary>
    public IReadOnlyList<Guid> Uuids { get; init; } = [];

    /// <summary>
    /// Preserves the order of the specified UUIDs.
    /// API parameter: by_uuids_ordered.
    /// </summary>
    public bool PreserveUuidOrder { get; init; }
}