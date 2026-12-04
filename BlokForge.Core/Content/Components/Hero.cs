using System.Text.Json.Serialization;
using Adliance.Storyblok;
using Adliance.Storyblok.Attributes;
using BlokForge.Core.Content.Models;

namespace BlokForge.Core.Content.Components;

[StoryblokComponent("hero")]
public class Hero : StoryblokComponent
{
    [JsonPropertyName("tagline")] 
    public string? Tagline { get; set; }
    
    [JsonPropertyName("title")] 
    public string? Title { get; set; }
    
    [JsonPropertyName("description")] 
    public RichTextDocument? Description { get; set; }

    [JsonPropertyName("ctas")]
    public Link[]? Ctas { get; set; }
}
