using System.Text.Json.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Components;

public class PageComponent : Component 
{
    [JsonPropertyName("body")] 
    public Component[] Body { get; set; } = [];
}