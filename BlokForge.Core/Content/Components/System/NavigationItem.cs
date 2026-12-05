using System.Text.Json.Serialization;
using Adliance.Storyblok;
using Adliance.Storyblok.Attributes;

namespace BlokForge.Core.Content.Components.System;

[StoryblokComponent("navigation_item", "NavigationItem")]
public class NavigationItem : StoryblokComponent
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("subtitle")]
    public string? Subtitle { get; set; }

    [JsonPropertyName("link")]
    public StoryblokLink? Link { get; set; }

    [JsonPropertyName("sub_items")]
    public List<NavigationItem> SubItems { get; set; } = [];
}