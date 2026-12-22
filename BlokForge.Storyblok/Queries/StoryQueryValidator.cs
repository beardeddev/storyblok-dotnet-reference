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
            throw new ArgumentException("Invalid story version.", nameof(query));
        }

        QueryValidation.ValidateResolution(
            query.ResolveLinks,
            query.ResolveLinksLevel,
            query.ResolveLevel,
            query.ResolveRelations,
            query.ResolveLinksInRelations,
            nameof(query));

        QueryValidation.ValidateFields(query.IncludingFields, nameof(query.IncludingFields));
        QueryValidation.ValidateFields(query.ExcludingFields, nameof(query.ExcludingFields));
        QueryValidation.ValidateFields(query.ExcludingStoryFields, nameof(query.ExcludingStoryFields));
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
                if (!Guid.TryParseExact(query.Identifier, "D", out var uuid) ||
                    uuid == Guid.Empty ||
                    !string.Equals(query.Identifier, uuid.ToString("D"), StringComparison.OrdinalIgnoreCase))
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