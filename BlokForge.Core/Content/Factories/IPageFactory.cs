using BlokForge.Core.Content.ViewModels;

namespace BlokForge.Core.Content.Factories;

public interface IPageFactory
{
    Task<PageViewModel?> CreateAsync(string slug, Uri requestUri, string culture = "en");
}