using BlokForge.Core.Content.Clients;
using BlokForge.Core.Content.Components.System;
using BlokForge.Storyblok;
using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Queries;

namespace BlokForge.Core.Content.Services;

public class SiteSettingsService(IBlokForgeClient blokForgeClient) : ISiteSettingsService
{
    public async Task<Story<SiteSettings>?> GetSiteSettingsAsync(string culture = "en")
    {
        var story = await blokForgeClient.Story<SiteSettings>()
            .WithSlug("_system/_settings")
            .ResolveRelations("settings.main_navigation", "settings.footer_navigation")
            .ResolveLinks(LinkResolution.Url) 
            .ResolveLinksInRelations()
            .LoadAsync();

        return story;
    }
}