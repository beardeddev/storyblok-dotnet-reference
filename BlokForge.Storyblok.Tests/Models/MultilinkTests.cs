using System.Text.Json;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok.Tests.Models;

public sealed class MultilinkTests
{
    [Theory]
    [InlineData("story", "/resolved", "/original", "old", null, "/resolved")]
    [InlineData("story", null, "/original", null, null, null)]
    [InlineData("story", null, null, "old", null, null)]
    [InlineData("url", null, "https://example.test", "old", null, "https://example.test")]
    [InlineData("email", null, null, null, "contact@example.test", "mailto:contact@example.test")]
    [InlineData("email", null, null, null, "", null)]
    [InlineData("email", null, null, null, " ", null)]
    [InlineData("asset", null, "https://example.test/file.pdf", null, null, "https://example.test/file.pdf")]
    [InlineData("other", "/resolved", "/original", "old", null, null)]
    [InlineData(null, "/resolved", "/original", "old", null, null)]
    public void HrefFollowsLinkType(
        string? type, string? resolved, string? url, string? cached, string? email, string? expected)
    {
        var link = new Multilink { LinkType = type, ResolvedUrl = resolved, Url = url, CachedUrl = cached, Email = email };

        var href = link.Href;

        Assert.Equal(expected, href);
    }

    [Theory]
    [InlineData("/page", null, "/page")]
    [InlineData("/page", "details", "/page#details")]
    [InlineData("/page", "#details", "/page#details")]
    [InlineData("/page?view=full", "details", "/page?view=full#details")]
    [InlineData("/page?view=full#old", "details", "/page?view=full#details")]
    [InlineData("/page#old", null, "/page#old")]
    [InlineData("/page#old", "#", "/page#old")]
    [InlineData("/page", "#café & tea/1", "/page#caf%C3%A9%20%26%20tea%2F1")]
    [InlineData(null, "details", null)]
    public void InternalHrefUsesTheAnchorWithoutChangingTheDestination(string? destination, string? anchor, string? href)
    {
        var link = new Multilink { LinkType = "story", ResolvedUrl = destination, Anchor = anchor, CachedUrl = "/old" };

        var actual = link.Href;

        Assert.Equal(destination, link.ResolvedUrl);
        Assert.Equal(anchor, link.Anchor);
        Assert.Equal(href, actual);
    }

    [Theory]
    [InlineData("url", "https://example.test/page#existing", null, "https://example.test/page#existing")]
    [InlineData("email", null, "contact@example.test", "mailto:contact@example.test")]
    [InlineData("asset", "https://example.test/file.pdf", null, "https://example.test/file.pdf")]
    public void NonStoryHrefKeepsItsExistingBehaviorWhenAnAnchorIsPresent(
        string type, string? url, string? email, string expected)
    {
        var link = new Multilink { LinkType = type, Url = url, Email = email, Anchor = "unused" };

        var href = link.Href;

        Assert.Null(link.ResolvedUrl);
        Assert.Equal("unused", link.Anchor);
        Assert.Equal(expected, href);
    }

    [Fact]
    public void JsonRoundTripPreservesDestinationFieldsAndOmitsHref()
    {
        const string json = """{"linktype":"story","resolved_url":"/current","url":"/original","cached_url":"old"}""";
        var link = JsonSerializer.Deserialize<Multilink>(json)!;

        using var serialized = JsonDocument.Parse(JsonSerializer.Serialize(link));

        Assert.Equal("/current", link.ResolvedUrl);
        Assert.Equal("/current", link.Href);
        Assert.Equal("/original", link.Url);
        Assert.Equal("old", link.CachedUrl);
        Assert.Equal("/current", serialized.RootElement.GetProperty("resolved_url").GetString());
        Assert.Equal("/original", serialized.RootElement.GetProperty("url").GetString());
        Assert.Equal("old", serialized.RootElement.GetProperty("cached_url").GetString());
        Assert.DoesNotContain(serialized.RootElement.EnumerateObject(),
            property => property.Name.Equals("href", StringComparison.OrdinalIgnoreCase));
    }
}
