using System.Text.Json;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Tests.Infrastructure;

internal static class TestResponses
{
    public static string Read(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name + "-response.json"));

    public static StoryResponse Parse(string json) =>
        JsonSerializer.Deserialize<StoryResponse>(json)!;
}
