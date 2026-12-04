using System.Text.Json.Serialization;
using Adliance.Storyblok;
using Adliance.Storyblok.Attributes;
using BlokForge.Core.Content.Models;

namespace BlokForge.Core.Content.Components;

[StoryblokComponent("link")]
public class Link : StoryblokComponent
{
    [JsonPropertyName("text")] 
    public string? Text { get; set; }
    
    [JsonPropertyName("type")] 
    public string? Type { get; set; }
    
    [JsonPropertyName("ref")] 
    public StoryblokLinkModel? Ref { get; set; }
}
