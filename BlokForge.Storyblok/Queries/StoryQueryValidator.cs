using System.Globalization;

namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Validates single-story query parameters before request construction.
/// </summary>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2/stories/retrieve-a-single-story">
/// Retrieve a Single Story</see> for the official API documentation.
/// </remarks>
internal static class StoryQueryValidator
{
    public static void Validate(StoryQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        ValidateIdentifier(query);

        if (!Enum.IsDefined(query.Version))
        {
            throw new ArgumentException(
                "Invalid story version.", nameof(query));
        }

        if (!Enum.IsDefined(query.ResolveLinks))
        {
            throw new ArgumentException(
                "Invalid link resolution mode.", nameof(query));
        }

        if (query.ResolveLinksLevel is not null and not (1 or 2))
        {
            throw new ArgumentException(
                "Link resolution level must be 1 or 2.", nameof(query));
        }

        if (query.ResolveLevel is not null and not 2)
        {
            throw new ArgumentException(
                "Relation resolution level must be 2.", nameof(query));
        }

        ValidateFields(query.ResolveRelations, nameof(query.ResolveRelations));
        ValidateFields(query.IncludingFields, nameof(query.IncludingFields));
        ValidateFields(query.ExcludingFields, nameof(query.ExcludingFields));
        ValidateFields(query.ExcludingStoryFields, nameof(query.ExcludingStoryFields));

        foreach (var field in query.ResolveRelations)
        {
            var parts = field.Split('.');

            if (parts.Length != 2 ||
                parts.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException(
                    "Relation fields must use component.field notation.",
                    nameof(query));
            }
        }

        if (query.ResolveLinksInRelations &&
            (query.ResolveLinks == LinkResolution.None ||
             query.ResolveRelations.Count == 0))
        {
            throw new ArgumentException(
                "Resolving links in relations requires both " +
                "link resolution and relation resolution.",
                nameof(query));
        }
    }

    private static void ValidateIdentifier(StoryQuery query)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query.Identifier);

        switch (query.FindBy)
        {
            case StoryFindBy.Slug:
                ValidateSlug(query.Identifier);
                break;

            case StoryFindBy.Id:
                if (!query.Identifier.All(char.IsAsciiDigit) ||
                    !long.TryParse(
                        query.Identifier,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out var id) ||
                    id <= 0)
                {
                    throw new ArgumentException(
                        "Story ID must be a positive integer.",
                        nameof(query));
                }
                break;

            case StoryFindBy.Uuid:
                if (!Guid.TryParseExact(query.Identifier, "D", out var uuid) &&
                    string.Equals(
                        query.Identifier,
                        uuid.ToString("D"),
                        StringComparison.OrdinalIgnoreCase) ||
                    uuid == Guid.Empty)
                {
                    throw new ArgumentException(
                        "Story UUID must be a valid, non-empty UUID.",
                        nameof(query));
                }

                break;

            default:
                throw new ArgumentException(
                    "Invalid story lookup mode.", nameof(query));
        }
    }

    private static void ValidateSlug(string slug)
    {
        if (slug.Contains('\\') ||
            slug.Any(char.IsControl) ||
            slug.Split('/').Any(segment => segment is "." or ".."))
        {
            throw new ArgumentException(
                "Story slug contains invalid path segments.",
                nameof(slug));
        }
    }

    private static void ValidateFields(
        IReadOnlyList<string> fields,
        string propertyName)
    {
        ArgumentNullException.ThrowIfNull(fields, propertyName);

        if (fields.Any(field =>
                string.IsNullOrWhiteSpace(field) ||
                field.Contains(',')))
        {
            throw new ArgumentException(
                "Field names must be non-empty individual values.",
                propertyName);
        }
    }
}