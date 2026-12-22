using System.Text.Json.Nodes;
using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Resolvers;
using BlokForge.Storyblok.Tests.Infrastructure;

namespace BlokForge.Storyblok.Tests.Resolvers;

public sealed class LinkResolverTests
{
    private const string Destination = "00000000-0000-4000-8000-000000000021";

    [Fact]
    public void ResolvesLinksAcrossMaterializedNavigationLevelsWithoutChangingOriginalFields()
    {
        var response = TestResponses.Parse(TestResponses.Read("settings"));
        RelationResolver.Resolve(response, ["settings.main_navigation"]);
        var items = response.Story["content"]!["main_navigation"]!["items"]!;
        var product = items[0]!;
        var widgets = product["children"]![0]!;
        var specs = widgets["children"]![0]!;
        var productLink = Assert.IsType<JsonObject>(product["link"]);
        var expectedLink = productLink.DeepClone();
        expectedLink["resolved_url"] = "/products";

        LinkResolver.Resolve(response);

        Assert.True(JsonNode.DeepEquals(expectedLink, productLink));
        Assert.Equal("/products/widgets", (string?)widgets["link"]!["resolved_url"]);
        Assert.Equal("/products/widgets/specs", (string?)specs["link"]!["resolved_url"]);
        Assert.Equal("/products", (string?)items[1]!["link"]!["resolved_url"]);
    }

    [Fact]
    public void RepeatedLinkResolutionRetainsTheSameDestination()
    {
        var response = Parse(
            $$"""{"fieldtype":"multilink","linktype":"story","id":"{{Destination}}"}""",
            $$"""[{"uuid":"{{Destination}}","url":"/new"}]""");
        LinkResolver.Resolve(response);
        var resolved = response.Story.DeepClone();

        LinkResolver.Resolve(response);

        Assert.Equal("/new", (string?)response.Story["content"]!["resolved_url"]);
        Assert.True(JsonNode.DeepEquals(resolved, response.Story));
    }

    [Fact]
    public void Resolve_RemovesSuppliedResolvedUrl_WhenLinksAreNull()
    {
        var response = ParseWithSuppliedResolvedUrl("null");

        LinkResolver.Resolve(response);

        AssertSuppliedResolvedUrlWasRemoved(response);

        var resolved = response.Story.DeepClone();
        LinkResolver.Resolve(response);

        Assert.True(JsonNode.DeepEquals(resolved, response.Story));
    }

    [Fact]
    public void Resolve_RemovesSuppliedResolvedUrl_WhenLinksAreEmpty()
    {
        var response = ParseWithSuppliedResolvedUrl("[]");

        LinkResolver.Resolve(response);

        AssertSuppliedResolvedUrlWasRemoved(response);
    }

    [Fact]
    public void Resolve_RemovesSuppliedResolvedUrl_WhenDestinationIsMissing()
    {
        var response = ParseWithSuppliedResolvedUrl(
            """[{"uuid":"00000000-0000-4000-8000-000000000022","url":"/unrelated"}]""");

        LinkResolver.Resolve(response);

        AssertSuppliedResolvedUrlWasRemoved(response);
    }

    [Fact]
    public void Resolve_ReplacesSuppliedResolvedUrl_WithAuthoritativeUrl()
    {
        var response = ParseWithSuppliedResolvedUrl(
            $$"""[{"uuid":"{{Destination}}","url":"/authoritative"}]""");

        LinkResolver.Resolve(response);

        var link = Assert.IsType<JsonObject>(response.Story["content"]);
        Assert.Equal("/authoritative", (string?)link["resolved_url"]);
        Assert.Equal("/original", (string?)link["url"]);
        Assert.Equal("/cached", (string?)link["cached_url"]);
    }

    [Fact]
    public void Resolve_RemovesSuppliedResolvedUrl_WhenDestinationHasNoUrl()
    {
        var response = ParseWithSuppliedResolvedUrl(
            $$"""[{"uuid":"{{Destination}}","url":" ","real_path":null}]""");

        LinkResolver.Resolve(response);

        AssertSuppliedResolvedUrlWasRemoved(response);
    }

    [Fact]
    public void RemovesSuppliedResolvedUrlFromStoryLinkWithoutFieldTypeOrDestination()
    {
        var response = Parse(
            $$"""{"linktype":"story","id":"{{Destination}}","resolved_url":"/payload-supplied","url":"/original","cached_url":"/cached"}""",
            "[]");

        LinkResolver.Resolve(response);

        AssertSuppliedResolvedUrlWasRemoved(response);
    }

    [Fact]
    public void ResolvesStoryLinkWithoutFieldTypeWhenApiDestinationMatches()
    {
        var response = Parse(
            $$"""{"linktype":"story","id":"{{Destination}}","resolved_url":"/payload-supplied","url":"/original","cached_url":"/cached"}""",
            $$"""[{"uuid":"{{Destination}}","url":"/authoritative"}]""");

        LinkResolver.Resolve(response);

        var link = Assert.IsType<JsonObject>(response.Story["content"]);
        Assert.Equal("/authoritative", (string?)link["resolved_url"]);
        Assert.Equal("/original", (string?)link["url"]);
        Assert.Equal("/cached", (string?)link["cached_url"]);
    }

    [Theory]
    [InlineData("\"/url\"", "\"/real\"", "\"/path\"", "\"slug\"", "/url")]
    [InlineData("\" \"", "\"/real\"", "\"/path\"", "\"slug\"", "/real")]
    [InlineData("null", "123", "\"/path\"", "\"slug\"", "/path")]
    [InlineData("null", "null", "null", "\"slug\"", "slug")]
    [InlineData("\" \"", "null", "123", "\"\"", null)]
    public void SelectsFirstUsableDestinationInSdkPrecedenceOrder(
        string url, string realPath, string path, string fullSlug, string? expected)
    {
        var response = Parse(
            $$"""{"fieldtype":"multilink","linktype":"story","id":"{{Destination}}","cached_url":"old"}""",
            $$"""[{"uuid":"{{Destination}}","url":{{url}},"real_path":{{realPath}},"path":{{path}},"full_slug":{{fullSlug}}}]""");

        LinkResolver.Resolve(response);

        Assert.Equal(expected, (string?)response.Story["content"]!["resolved_url"]);
    }

    [Theory]
    [InlineData("multilink", "url")]
    [InlineData("multilink", "email")]
    [InlineData("multilink", "asset")]
    [InlineData("text", "story")]
    [InlineData(null, null)]
    public void LeavesNonStoryMultilinksAndUnrelatedObjectsUnchanged(string? fieldType, string? linkType)
    {
        var response = Parse(
            $$"""{"fieldtype":"{{fieldType}}","linktype":"{{linkType}}","id":"{{Destination}}","uuid":"{{Destination}}","url":"original","resolved_url":"/payload-supplied","cached_url":"/cached"}""",
            $$"""[{"uuid":"{{Destination}}","url":"/new"}]""");
        var original = response.Story.DeepClone();

        LinkResolver.Resolve(response);

        Assert.True(JsonNode.DeepEquals(original, response.Story));
    }

    [Theory]
    [InlineData("")]
    [InlineData(", \"id\": \"bad-uuid\"")]
    [InlineData(", \"id\": 123")]
    [InlineData(", \"id\": \"00000000-0000-4000-8000-000000000022\"")]
    public void LeavesLinkUnresolvedWhenItsIdCannotBeMatched(string id)
    {
        var response = Parse(
            $$"""{"fieldtype":"multilink","linktype":"story","cached_url":"old"{{id}}}""",
            $$"""[{"uuid":"{{Destination}}","url":"/new"}]""");
        var original = response.Story.DeepClone();

        LinkResolver.Resolve(response);

        Assert.True(JsonNode.DeepEquals(original, response.Story));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    [InlineData("""[{"url":"/new"}]""")]
    [InlineData("""[{"uuid":"bad-uuid","url":"/new"}]""")]
    public void NeverSubstitutesCachedUrlWhenNoDestinationCanBeResolved(string? links)
    {
        var response = Parse(
            $$"""{"fieldtype":"multilink","linktype":"story","id":"{{Destination}}","cached_url":"old"}""",
            links);
        var original = response.Story.DeepClone();

        LinkResolver.Resolve(response);

        Assert.True(JsonNode.DeepEquals(original, response.Story));
    }

    private static StoryResponse ParseWithSuppliedResolvedUrl(string links) =>
        Parse(
            $$"""
            {
              "fieldtype": "multilink",
              "linktype": "story",
              "id": "{{Destination}}",
              "resolved_url": "/payload-supplied",
              "url": "/original",
              "cached_url": "/cached"
            }
            """,
            links);

    private static void AssertSuppliedResolvedUrlWasRemoved(StoryResponse response)
    {
        var link = Assert.IsType<JsonObject>(response.Story["content"]);
        Assert.False(link.ContainsKey("resolved_url"));
        Assert.Equal("/original", (string?)link["url"]);
        Assert.Equal("/cached", (string?)link["cached_url"]);
    }

    private static StoryResponse Parse(string content, string? links)
    {
        var linksProperty = links is null ? "" : $", \"links\": {links}";
        return TestResponses.Parse($$"""{"story":{"content":{{content}}}{{linksProperty}}}""");
    }
}
