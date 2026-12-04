using Adliance.Storyblok;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace BlokForge.Core.ViewComponents;

public sealed class StoryblokBlockViewComponent(IViewComponentSelector selector, IViewComponentHelper helper) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(StoryblokComponent blok)
    {
        var descriptor = selector.SelectComponent(blok.Component);

        if (descriptor is not null && descriptor.TypeInfo.AsType() != GetType())
        {
            if (helper is IViewContextAware contextualizable)
            {
                contextualizable.Contextualize(ViewContext);
            }

            var result = await helper.InvokeAsync(descriptor.TypeInfo.AsType(), blok);

            return new HtmlContentViewComponentResult(result);
        }

        var path = GetViewName(blok);
        return View(path, blok);
    }

    private string GetViewName(StoryblokComponent blok)
    {
        var componentName = GetComponentName(blok.Component);
        return $"~/Pages/Components/{componentName}/{componentName}.cshtml";
    }

    private static string GetComponentName(string component) => string.Concat(
            component.Split('_', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
}