namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Represents a filter applied to a story content field.
/// </summary>
public sealed record StoryFilter(
    string Field,
    FilterOperator Operator,
    IReadOnlyList<string> Values);