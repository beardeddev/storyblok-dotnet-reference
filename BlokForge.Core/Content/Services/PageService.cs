using BlokForge.Core.Content.Clients;
using BlokForge.Core.Content.Components;
using BlokForge.Storyblok;
using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Queries;

namespace BlokForge.Core.Content.Services;

public class PageService(IBlokForgeClient blokForgeClient) : IPageService
{
    public async Task<Story<PageComponent>?> GetPageAsync(string slug, string culture = "en")
    {
        var story = await blokForgeClient.Story<PageComponent>()
            .WithSlug(slug)
            .ResolveLinks(LinkResolution.Url)
            .LoadAsync();

        return story;
    }
}