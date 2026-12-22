namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Represents the query parameters for retrieving a single story
/// through the Storyblok Content Delivery API v2.
/// </summary>
/// <remarks>
/// Endpoint: GET /v2/cdn/stories/:identifier.
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-a-single-story">
/// Retrieve a Single Story</see> for the official API documentation.
/// </remarks>
public sealed record StoryQuery : StoryQueryBase
{
    /// <summary>
    /// The numeric ID, UUID or full slug of the story to retrieve.
    /// </summary>
    public required string Identifier { get; init; }

    /// <summary>
    /// Specifies how the story identifier is interpreted.
    /// UUID-based retrieval requires find_by=uuid.
    /// API parameter: find_by.
    /// </summary>
    public StoryFindBy FindBy { get; init; } = StoryFindBy.Slug;

    /// <summary>
    /// Specifies the content fields to exclude from the response.
    /// API parameter: excluding_fields.
    /// </summary>
    public IReadOnlyList<string> ExcludingFields { get; init; } = [];

    /// <summary>
    /// Specifies the content fields to include in the response.
    /// Takes precedence over ExcludingFields.
    /// API parameter: including_fields.
    /// </summary>
    public IReadOnlyList<string> IncludingFields { get; init; } = [];

    /// <summary>
    /// Specifies the top-level story properties to exclude
    /// from the response, rather than fields within the content object.
    /// API parameter: excluding_story_fields.
    /// </summary>
    public IReadOnlyList<string> ExcludingStoryFields { get; init; } = [];

    /// <summary>
    /// Specifies comma-separated original_uuid:variant_uuid mappings
    /// for resolving experiment variants in related stories.
    /// API parameter: resolve_experiment_variants.
    /// </summary>
    public string? ResolveExperimentVariants { get; init; }

    /// <summary>
    /// Includes taxonomy terms assigned to the story.
    /// API parameter: with_taxonomy_terms.
    /// </summary>
    public bool WithTaxonomyTerms { get; init; }
}