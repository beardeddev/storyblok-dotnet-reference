using BlokForge.Core.Content.Components.System;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Services;

public interface ISiteSettingsService
{
    Task<Story<SiteSettings>?> GetSiteSettingsAsync(string culture = "en");
}