using System.Text.Json.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Tests.TestModels;

public sealed class TestSiteSettings : Component
{
    [JsonPropertyName("main_navigation")]
    public TestNavigation? MainNavigation { get; init; }

    [JsonPropertyName("footer_navigation")]
    public TestNavigation? FooterNavigation { get; init; }
}

public sealed class TestNavigation : Component
{
    [JsonPropertyName("items")]
    public List<TestNavigationItem> Items { get; init; } = [];
}

public sealed class TestNavigationItem : Component
{
    [JsonPropertyName("label")]
    public string? Label { get; init; }

    [JsonPropertyName("link")]
    public Multilink? Link { get; init; }

    [JsonPropertyName("image")]
    public Asset? Image { get; init; }

    [JsonPropertyName("children")]
    public List<TestNavigationItem> Children { get; init; } = [];
}

public sealed class TestPage : Component
{
    [JsonPropertyName("body")]
    public List<Component> Body { get; init; } = [];
}

public sealed class TestHero : Component
{
    [JsonPropertyName("headline")]
    public string? Headline { get; init; }

    [JsonPropertyName("image")]
    public Asset? Image { get; init; }

    [JsonPropertyName("children")]
    public List<Component> Children { get; init; } = [];
}

public sealed class TestTeaser : Component
{
    [JsonPropertyName("headline")]
    public string? Headline { get; init; }

    [JsonPropertyName("cta")]
    public Multilink? Cta { get; init; }
}

public sealed class TestDatedPage : Component
{
    [JsonPropertyName("starts_at")]
    public DateTime StartsAt { get; init; }

    [JsonPropertyName("ends_at")]
    public DateTime? EndsAt { get; init; }
}
