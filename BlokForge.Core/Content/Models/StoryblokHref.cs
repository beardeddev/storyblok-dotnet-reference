namespace BlokForge.Core.Content.Models;

public static class StoryblokHref
{
    public static string? SafeHref(string? value)
    {
        var href = value?.Trim();
        if (string.IsNullOrEmpty(href) || href.Any(char.IsControl) || href.Contains('\\'))
        {
            return null;
        }

        if (!Uri.TryCreate(href, UriKind.RelativeOrAbsolute, out var uri))
        {
            return null;
        }

        return !uri.IsAbsoluteUri || uri.Scheme is "https" or "http" or "mailto" or "tel"
            ? href
            : null;
    }
}
