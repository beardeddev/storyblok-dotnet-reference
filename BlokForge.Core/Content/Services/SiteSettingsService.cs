using Adliance.Storyblok;
using BlokForge.Core.Content.Clients;
using BlokForge.Core.Content.Components.System;

namespace BlokForge.Core.Content.Services;

public class SiteSettingsService(IBlokForgeClient blokForgeClient) : ISiteSettingsService
{
    public async Task<StoryblokStory<SiteSettings>?> GetSiteSettingsAsync(string culture = "en")
    {
        var story = await blokForgeClient.Story()
            .WithSlug("_system/_settings")
            .ResolveRelations("settings.main_navigation,settings.footer_navigation")
            .ResolveLinks(ResolveLinksType.Url)
            .Load();

        return story?.Content is SiteSettings
            ? new StoryblokStory<SiteSettings>(story)
            : null;
    }
}