using System.Text.Json.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Components.System;

public class Navigation : Component
{
    [JsonPropertyName("items")]
    public List<NavigationItem> Items { get; init; } = [];
}