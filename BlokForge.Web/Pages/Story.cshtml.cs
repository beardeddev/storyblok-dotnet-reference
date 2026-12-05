using Adliance.Storyblok;
using BlokForge.Core.Content.Components;
using BlokForge.Core.Content.Factories;
using BlokForge.Core.Content.ViewModels;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BlokForge.Web.Pages;

public class Story(IPageFactory pageFactory) : PageModel
{
    public PageViewModel? StoryModel { get; private set; } = null!;
    
    public async Task<IActionResult> OnGetAsync(string? path)
    {
        StoryModel = await pageFactory.CreateAsync(path ?? "/home", new Uri(Request.GetEncodedUrl()));

        if (StoryModel is null)
        {
            return NotFound();
        }

        return Page();
    }
}