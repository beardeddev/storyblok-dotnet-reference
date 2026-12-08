namespace BlokForge.Storyblok.Queries;

/// <summary>
/// Value	API behavior
/// None	Omit parameter
/// Url	    Minimal routing information
/// Link	Extended link metadata
/// Story	Complete referenced story
/// </summary>
public enum LinkResolution
{
    None,
    Url,
    Link,
    Story
}