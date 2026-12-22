namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Provides common validation rules for Storyblok queries.
/// </summary>
internal static class QueryValidation
{
    /// <summary>
    /// Validates common story resolution parameters.
    /// </summary>
    public static void ValidateResolution(StoryQueryBase query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!Enum.IsDefined(query.ResolveLinks))
        {
            throw new ArgumentException("Invalid link resolution mode.", nameof(query));
        }

        if (query.ResolveLinksLevel is not null and not (1 or 2))
        {
            throw new ArgumentException("Link resolution level must be 1 or 2.", nameof(query));
        }

        if (query.ResolveLevel is not null and not 2)
        {
            throw new ArgumentException("Relation resolution level must be 2.", nameof(query));
        }

        ValidateFields(query.ResolveRelations, nameof(query.ResolveRelations));

        foreach (var field in query.ResolveRelations)
        {
            var parts = field.Split('.');

            if (parts.Length != 2 || parts.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("Relation fields must use component.field notation.", nameof(query));
            }
        }

        if (query.ResolveLinksInRelations &&
            (query.ResolveLinks == LinkResolution.None || query.ResolveRelations.Count == 0))
        {
            throw new ArgumentException(
                "Resolving links in relations requires both link resolution and relation resolution.",
                nameof(query));
        }
    }

    /// <summary>
    /// Validates a collection of individual field names.
    /// </summary>
    public static void ValidateFields(IReadOnlyList<string> fields, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(fields, propertyName);

        if (fields.Any(field => string.IsNullOrWhiteSpace(field) || field.Contains(',')))
        {
            throw new ArgumentException("Field names must be non-empty individual values.", propertyName);
        }
    }
}