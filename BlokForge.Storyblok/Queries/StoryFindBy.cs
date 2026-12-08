namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Important: Slug and Id are our SDK-level distinctions.
/// The actual API only requires find_by=uuid when retrieving by UUID.
/// We shouldn't serialize the other enum values into query parameters.
/// </summary>
public enum StoryFindBy
{
    Slug,
    Id,
    Uuid
}
