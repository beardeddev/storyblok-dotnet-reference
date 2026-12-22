namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Provides common validation rules for Storyblok queries.
/// </summary>
internal static class QueryValidation
{
    public static void ValidateResolution(
        LinkResolution resolveLinks,
        int? resolveLinksLevel,
        int? resolveLevel,
        IReadOnlyList<string> resolveRelations,
        bool resolveLinksInRelations,
        string parameterName)
    {
        if (!Enum.IsDefined(resolveLinks))
        {
            throw new ArgumentException("Invalid link resolution mode.", parameterName);
        }

        if (resolveLinksLevel is not null and not (1 or 2))
        {
            throw new ArgumentException("Link resolution level must be 1 or 2.", parameterName);
        }

        if (resolveLevel is not null and not 2)
        {
            throw new ArgumentException("Relation resolution level must be 2.", parameterName);
        }

        ValidateFields(resolveRelations, nameof(StoryQuery.ResolveRelations));

        foreach (var field in resolveRelations)
        {
            var parts = field.Split('.');

            if (parts.Length != 2 || parts.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("Relation fields must use component.field notation.", parameterName);
            }
        }

        if (resolveLinksInRelations &&
            (resolveLinks == LinkResolution.None || resolveRelations.Count == 0))
        {
            throw new ArgumentException(
                "Resolving links in relations requires both link resolution and relation resolution.",
                parameterName);
        }
    }

    public static void ValidateFields(IReadOnlyList<string> fields, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(fields, propertyName);

        if (fields.Any(field => string.IsNullOrWhiteSpace(field) || field.Contains(',')))
        {
            throw new ArgumentException("Field names must be non-empty individual values.", propertyName);
        }
    }
}