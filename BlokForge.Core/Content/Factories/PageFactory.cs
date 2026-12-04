using BlokForge.Core.Content.Components.System;
using BlokForge.Core.Content.Services;
using BlokForge.Core.Content.ViewModels;

namespace BlokForge.Core.Content.Factories;

public class PageFactory(IPageService pageService, ISiteSettingsService siteSettingsService) : IPageFactory
{
    public async Task<PageViewModel?> CreateAsync(string slug, string culture = "en")
    {
        var pageTask = pageService.GetPageAsync(slug, culture);
        var settingsTask = siteSettingsService.GetSiteSettingsAsync();

        await Task.WhenAll(pageTask, settingsTask);

        var page = await pageTask;
        var settings = await settingsTask;

        if (page is null)
        {
            return null;
        }

        if (settings is null)
        {
            throw new InvalidOperationException(
                "Site settings could not be resolved.");
        }


        return new PageViewModel
        {
            Content = page.Content,
            Settings = settings.Content,
            MainNavigation = settings.Content.MainNavigation?.Content as Navigation,
            FooterNavigation = settings.Content.FooterNavigation?.Content as Navigation
        };
    }
}