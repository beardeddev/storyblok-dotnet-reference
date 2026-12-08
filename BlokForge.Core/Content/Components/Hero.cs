using System.Text.Json.Serialization;
using BlokForge.Core.Content.Models;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Components;

public class Hero : Component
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
