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

        if (uri.IsAbsoluteUri)
        {
            return uri.Scheme is "https" or "http" or "mailto" or "tel"
                ? href
                : null;
        }

        if (href.StartsWith("//", StringComparison.Ordinal))
        {
            return null;
        }

        return href[0] is '/' or '#' ? href : $"/{href}";
    }
}
