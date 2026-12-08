namespace BlokForge.Storyblok.Tests.Infrastructure;

internal static class QueryParameters
{
    public static Dictionary<string, string> Decode(string query) =>
        query.TrimStart('?').Split('&')
            .Select(parameter => parameter.Split('=', 2))
            .ToDictionary(pair => Uri.UnescapeDataString(pair[0]), pair => Uri.UnescapeDataString(pair[1]));
}
