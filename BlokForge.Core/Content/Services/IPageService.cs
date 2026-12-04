using Adliance.Storyblok;
using BlokForge.Core.Content.Components;

namespace BlokForge.Core.Content.Services;

public interface IPageService
{
    Task<StoryblokStory<PageComponent>?> GetPageAsync(string slug, string culture = "en");
}