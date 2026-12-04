using System.Text.Encodings.Web;
using BlokForge.Core.Content;
using BlokForge.Core.Content.Components;
using BlokForge.Core.Content.Models;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace BlokForge.Core.TagHelpers;

[HtmlTargetElement("a", Attributes = ModelAttributeName)]
public class StoryblokLinkTagHelper : TagHelper
{
    private const string ModelAttributeName = "model";

    [HtmlAttributeName(ModelAttributeName)]
    public Link? Model { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        if (Model is not { } link)
        {
            output.SuppressOutput();
            return;
        }

        output.Attributes.RemoveAll(ModelAttributeName);
        output.Attributes.SetAttribute("href", ResolveHref(link.Ref));
        if (string.Equals(link.Type, "button", StringComparison.OrdinalIgnoreCase))
        {
            output.AddClass("button", HtmlEncoder.Default);
        }

        if (!string.IsNullOrWhiteSpace(link.Ref?.Target))
        {
            output.Attributes.SetAttribute("target", link.Ref.Target);
        }

        if (output.Attributes.TryGetAttribute("target", out var target) &&
            string.Equals(target.Value?.ToString(), "_blank", StringComparison.OrdinalIgnoreCase))
        {
            var existingRel = output.Attributes["rel"]?.Value?.ToString();
            output.Attributes.SetAttribute("rel", string.IsNullOrWhiteSpace(existingRel)
                ? "noopener noreferrer"
                : $"{existingRel} noopener noreferrer");
        }

        if (!output.IsContentModified && (await output.GetChildContentAsync()).IsEmptyOrWhiteSpace)
        {
            output.Content.SetContent(link.Text ?? string.Empty);
        }
    }

    private static string ResolveHref(StoryblokLinkModel? link)
    {
        var href = StoryblokHref.SafeHref(link?.Url);
        var usesCachedUrl = href is null;
        href ??= StoryblokHref.SafeHref(link?.CachedUrl);
        if (href is null)
        {
            return "#";
        }

        if ((usesCachedUrl || link?.LinkType == "story") &&
            !href.StartsWith('/') && !href.StartsWith('#') &&
            !Uri.TryCreate(href, UriKind.Absolute, out _))
        {
            return "/" + href;
        }

        return href;
    }
}
