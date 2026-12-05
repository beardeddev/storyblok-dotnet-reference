using System.Text.Json.Serialization;
using Adliance.Storyblok;
using Adliance.Storyblok.Attributes;

namespace BlokForge.Core.Content.Components.System;

[StoryblokComponent("navigation", "Navigation")]
public class Navigation : StoryblokComponent
{
    [JsonPropertyName("items")]
    public List<NavigationItem> Items { get; init; } = [];
}