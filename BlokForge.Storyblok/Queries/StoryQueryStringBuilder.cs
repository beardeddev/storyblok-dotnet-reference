namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Converts single-story query parameters into a relative
/// Storyblok Content Delivery API request URI.
/// </summary>
internal static class StoryQueryStringBuilder
{
    /// <summary>
    /// Builds a relative request URI for retrieving a single story.
    /// </summary>
    public static string Build(StoryQuery query, string accessToken)
    {
        StoryQueryValidator.Validate(query);

        var builder = new QueryStringBuilder(query, accessToken);

        if (query.FindBy == StoryFindBy.Uuid)
        {
            builder.Add("find_by", "uuid");
        }

        builder.Add("excluding_fields", query.ExcludingFields);
        builder.Add("including_fields", query.IncludingFields);
        builder.Add("excluding_story_fields", query.ExcludingStoryFields);
        builder.Add("resolve_experiment_variants", query.ResolveExperimentVariants);
        builder.Add("with_taxonomy_terms", query.WithTaxonomyTerms);

        var identifier = string.Join("/", query.Identifier.Split('/').Select(Uri.EscapeDataString));

        return $"stories/{identifier}?{builder.Build()}";
    }
}