using Adliance.Storyblok;
using BlokForge.Core.Content.Components.System;

namespace BlokForge.Core.Content.Services;

public interface ISiteSettingsService
{
    Task<StoryblokStory<SiteSettings>?> GetSiteSettingsAsync(string culture = "en");
}