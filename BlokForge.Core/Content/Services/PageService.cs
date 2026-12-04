using Adliance.Storyblok;
using BlokForge.Core.Content.Clients;
using BlokForge.Core.Content.Components;

namespace BlokForge.Core.Content.Services;

public class PageService(IBlokForgeClient blokForgeClient) : IPageService
{
    public async Task<StoryblokStory<PageComponent>?> GetPageAsync(string slug, string culture = "en")
    {
        var story = await blokForgeClient.Story()
            .WithSlug(slug)
            .ResolveLinks(ResolveLinksType.Url)
            .Load();

        return story?.Content is not PageComponent ? null : new StoryblokStory<PageComponent>(story);
    }
}