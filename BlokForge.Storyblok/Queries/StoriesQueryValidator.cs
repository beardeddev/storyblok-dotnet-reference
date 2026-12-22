namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Validates query parameters for retrieving multiple stories.
/// </summary>
internal static class StoriesQueryValidator
{
    /// <summary>
    /// Validates the specified stories query.
    /// </summary>
    public static void Validate(StoriesQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!Enum.IsDefined(query.Version))
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Version),
                query.Version,
                "Unsupported story version.");
        }

        if (query.Page < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Page),
                query.Page,
                "Page must be greater than zero.");
        }

        if (query.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.PageSize),
                query.PageSize,
                "Page size must be between 1 and 100.");
        }
        
        QueryValidation.ValidateResolution(
            query.ResolveLinks,
            query.ResolveLinksLevel,
            query.ResolveLevel,
            query.ResolveRelations,
            query.ResolveLinksInRelations,
            nameof(query));
    }
}