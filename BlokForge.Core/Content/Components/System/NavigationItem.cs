using System.Text.Json.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Components.System;

public class NavigationItem : Component
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("subtitle")]
    public string? Subtitle { get; set; }

    [JsonPropertyName("link")]
    public Multilink? Link { get; set; }

    [JsonPropertyName("sub_items")]
    public List<NavigationItem> SubItems { get; set; } = [];
}