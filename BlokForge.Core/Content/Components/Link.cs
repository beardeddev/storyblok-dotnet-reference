using System.Text.Json.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Components;

public class Link : Component
{
    [JsonPropertyName("text")] 
    public string? Text { get; set; }
    
    [JsonPropertyName("type")] 
    public string? Type { get; set; }
    
    [JsonPropertyName("ref")] 
    public Multilink? Ref { get; set; }
}
