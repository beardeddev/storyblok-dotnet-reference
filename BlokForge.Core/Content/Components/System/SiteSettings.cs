using System.Text.Json.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Components.System;

public class SiteSettings : Component
{
    [JsonPropertyName("site_title")]
    public string SiteTitle { get; set; } = string.Empty;

    [JsonPropertyName("site_subtitle")]
    public string SiteSubtitle { get; set; } = string.Empty;

    [JsonPropertyName("site_logo")]
    public Asset? SiteLogo { get; set; }

    [JsonPropertyName("main_navigation")]
    public Navigation? MainNavigation { get; set; }

    [JsonPropertyName("footer_navigation")]
    public Navigation? FooterNavigation { get; set; }
}