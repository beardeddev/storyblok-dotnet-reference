using System.Text.Json.Serialization;
using Adliance.Storyblok;
using Adliance.Storyblok.Attributes;

namespace BlokForge.Core.Content.Components.System;

[StoryblokComponent("settings", "Settings")]
public class SiteSettings : StoryblokComponent
{
    [JsonPropertyName("site_title")]
    public string SiteTitle { get; set; } = string.Empty;

    [JsonPropertyName("site_subtitle")]
    public string SiteSubtitle { get; set; } = string.Empty;

    [JsonPropertyName("site_logo")]
    public StoryblokAsset? SiteLogo { get; set; }

    [JsonPropertyName("main_navigation")]
    public StoryblokStory? MainNavigation { get; set; }

    [JsonPropertyName("footer_navigation")]
    public StoryblokStory? FooterNavigation { get; set; }
}