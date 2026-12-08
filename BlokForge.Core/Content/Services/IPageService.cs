using BlokForge.Core.Content.Components;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.Services;

public interface IPageService
{
    Task<Story<PageComponent>?> GetPageAsync(string slug, string culture = "en");
}