
using System.Text.Json.Serialization;
using Adliance.Storyblok;
using Adliance.Storyblok.Attributes;

namespace BlokForge.Core.Content.Components;

[StoryblokComponent("page", "Page")]
public class PageComponent : StoryblokComponent 
{
    [JsonPropertyName("body")] 
    public StoryblokComponent[] Body { get; set; } = [];
}