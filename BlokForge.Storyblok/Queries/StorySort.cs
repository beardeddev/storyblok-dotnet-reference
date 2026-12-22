namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Represents a sorting criterion for a collection of stories.
/// </summary>
public sealed record StorySort(
    string Field,
    SortDirection Direction = SortDirection.Ascending,
    SortValueType ValueType = SortValueType.Default,
    SortNullPlacement NullPlacement = SortNullPlacement.Default);