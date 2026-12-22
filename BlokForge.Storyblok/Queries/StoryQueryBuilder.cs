using System.Globalization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Provides a fluent interface for constructing and executing
/// single-story queries.
/// </summary>
/// <typeparam name="T">The expected story content type.</typeparam>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-a-single-story">
/// Retrieve a Single Story</see> for the official API documentation.
/// </remarks>
public sealed class StoryQueryBuilder<T> : StoryQueryBuilderBase<StoryQuery, StoryQueryBuilder<T>>
{
    internal StoryQueryBuilder(IStoryblokClient client)
        : base(client, new StoryQuery { Identifier = string.Empty })
    {
    }

    /// <summary>
    /// Retrieves a story by its full slug.
    /// </summary>
    public StoryQueryBuilder<T> WithSlug(string slug)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        _query = _query with
        {
            Identifier = slug,
            FindBy = StoryFindBy.Slug
        };

        return this;
    }

    /// <summary>
    /// Retrieves a story by its numeric ID.
    /// </summary>
    public StoryQueryBuilder<T> WithId(long id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        _query = _query with
        {
            Identifier = id.ToString(CultureInfo.InvariantCulture),
            FindBy = StoryFindBy.Id
        };

        return this;
    }

    /// <summary>
    /// Retrieves a story by its UUID.
    /// API parameter: find_by=uuid.
    /// </summary>
    public StoryQueryBuilder<T> WithUuid(Guid uuid)
    {
        _query = _query with
        {
            Identifier = uuid.ToString(),
            FindBy = StoryFindBy.Uuid
        };

        return this;
    }
    
    /// <summary>
    /// Specifies content fields to exclude from the response.
    /// API parameter: excluding_fields.
    /// </summary>
    public StoryQueryBuilder<T> ExcludeFields(params string[] fields)
    {
        _query = _query with
        {
            ExcludingFields = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Specifies content fields to include in the response.
    /// API parameter: including_fields.
    /// </summary>
    public StoryQueryBuilder<T> IncludeFields(params string[] fields)
    {
        _query = _query with
        {
            IncludingFields = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Specifies top-level story properties to exclude from the response.
    /// API parameter: excluding_story_fields.
    /// </summary>
    public StoryQueryBuilder<T> ExcludeStoryFields(params string[] fields)
    {
        _query = _query with
        {
            ExcludingStoryFields = Array.AsReadOnly(fields.ToArray())
        };

        return this;
    }

    /// <summary>
    /// Specifies experiment variant mappings for related stories.
    /// API parameter: resolve_experiment_variants.
    /// </summary>
    public StoryQueryBuilder<T> ResolveExperimentVariants(string? mappings)
    {
        _query = _query with { ResolveExperimentVariants = mappings };

        return this;
    }

    /// <summary>
    /// Includes taxonomy terms assigned to the story.
    /// API parameter: with_taxonomy_terms.
    /// </summary>
    public StoryQueryBuilder<T> WithTaxonomyTerms(bool enabled = true)
    {
        _query = _query with { WithTaxonomyTerms = enabled };

        return this;
    }

    /// <summary>
    /// Validates and returns the constructed query.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The query parameters are invalid or incomplete.
    /// </exception>
    public StoryQuery Build()
    {
        StoryQueryValidator.Validate(_query);

        return _query;
    }

    /// <summary>
    /// Executes the constructed query and retrieves the story
    /// with strongly typed content.
    /// </summary>
    /// <param name="cancellationToken">
    /// Token used to cancel the request.
    /// </param>
    /// <returns>The requested story, or null if not found.</returns>
    public Task<Story<T>?> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        return _client.GetStoryAsync<T>(Build(), cancellationToken);
    }
}
