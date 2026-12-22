using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using BlokForge.Storyblok.Queries;
using BlokForge.Storyblok.Tests.Infrastructure;
using BlokForge.Storyblok.Tests.TestModels;
using Microsoft.Extensions.Options;

namespace BlokForge.Storyblok.Tests;

public sealed class StoryblokClientTests
{
    [Fact]
    public async Task SettingsPipelineResolvesTypedNavigationAndUsesAuthoritativeDestinations()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("settings"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var story = await client.Story<TestSiteSettings>()
            .WithSlug("_system/_settings")
            .ResolveRelations("settings.main_navigation", "settings.footer_navigation")
            .ResolveLinks(LinkResolution.Url)
            .ResolveLinksInRelations()
            .LoadAsync();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://delivery.example.test/v2/cdn/stories/_system/_settings",
            request.Uri.GetLeftPart(UriPartial.Path));
        var parameters = QueryParameters.Decode(request.Uri.Query);
        Assert.Equal("fake-token", parameters["token"]);
        Assert.Equal("published", parameters["version"]);
        Assert.Equal("settings.main_navigation,settings.footer_navigation", parameters["resolve_relations"]);
        Assert.Equal("url", parameters["resolve_links"]);
        Assert.Equal("1", parameters["resolve_links_in_relations"]);

        Assert.NotNull(story);
        Assert.Equal(3000000001L, story.Id);
        Assert.Equal(3000000030L, story.ParentId);
        Assert.Null(story.PublishedAt);
        Assert.Null(story.FirstPublishedAt);
        Assert.Null(story.UpdatedAt);
        Assert.Null(story.Language);
        Assert.Null(story.DefaultFullSlug);
        Assert.Null(story.TranslatedSlugs);
        Assert.Equal("settings", story.Content.ComponentName);
        Assert.Null(story.Content.FooterNavigation);
        var navigation = Assert.IsType<TestNavigation>(story.Content.MainNavigation);
        Assert.Equal("navigation", navigation.ComponentName);
        Assert.Collection(navigation.Items,
            products =>
            {
                AssertDestination(products, "Products", "/products", "old/destination-21");
                var widgets = Assert.Single(products.Children);
                AssertDestination(widgets, "Widgets", "/products/widgets", "old/destination-22");
                var specs = Assert.Single(widgets.Children);
                AssertDestination(specs, "Specs", "/products/widgets/specs", "old/destination-23");
                Assert.Empty(specs.Children);
            },
            allProducts =>
            {
                AssertDestination(allProducts, "All products", "/products", "old/destination-21");
                Assert.Empty(allProducts.Children);
            });
    }

    [Fact]
    public async Task HomepagePipelineDeserializesConcreteAndNestedBlocks()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var story = await client.Story<TestPage>().WithSlug("home").LoadAsync();

        Assert.Single(handler.Requests);
        Assert.NotNull(story);
        Assert.Equal("home", story.FullSlug);
        Assert.Collection(story.Content.Body,
            block =>
            {
                var hero = Assert.IsType<TestHero>(block);
                Assert.Equal("Welcome", hero.Headline);
                Assert.Equal("<!--#storyblok#{}-->", hero.Editable);
                Assert.NotNull(hero.Image);
                Assert.Equal("https://assets.example.test/hero.jpg", hero.Image.Filename);
                Assert.Equal("Mountain sunrise", hero.Image.Alt);
                var nested = Assert.IsType<TestTeaser>(Assert.Single(hero.Children));
                Assert.Equal("Learn more", nested.Headline);
                Assert.Equal("https://example.test/docs", nested.Cta?.Href);
            },
            block => Assert.Equal("Featured", Assert.IsType<TestTeaser>(block).Headline));
    }

    [Theory]
    [InlineData(true, false, false, null)]
    [InlineData(false, false, false, null)]
    [InlineData(false, false, true, "/authoritative")]
    [InlineData(true, true, false, null)]
    [InlineData(true, true, true, "/authoritative")]
    [InlineData(false, true, false, null)]
    [InlineData(false, true, true, "/authoritative")]
    public async Task InternalLinkHrefComesOnlyFromMatchingApiDestination(
        bool includeFieldType, bool varyPropertyCasing, bool matchingDestination, string? expectedHref)
    {
        const string linkId = "00000000-0000-4000-8000-000000000021";
        var destinationId = matchingDestination ? linkId : "00000000-0000-4000-8000-000000000022";
        var fieldTypeProperty = varyPropertyCasing ? "FieldType" : "fieldtype";
        var fieldType = includeFieldType ? $""" "{fieldTypeProperty}": "multilink", """ : "";
        var linkTypeProperty = varyPropertyCasing ? "LinkType" : "linktype";
        var idProperty = varyPropertyCasing ? "ID" : "id";
        var resolvedUrlProperty = varyPropertyCasing ? "Resolved_Url" : "resolved_url";
        var json = $$"""
            {
              "story": {
                "content": {
                  "component": "teaser",
                  "cta": {
                    {{fieldType}}
                    "{{linkTypeProperty}}": "story",
                    "{{idProperty}}": "{{linkId}}",
                    "{{resolvedUrlProperty}}": "/payload-supplied",
                    "cached_url": "/cached",
                    "url": "/original"
                  }
                }
              },
              "links": [
                {"uuid":"{{destinationId}}","url":"/authoritative"}
              ]
            }
            """;
        using var handler = new StubHttpHandler(json);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var story = await client.Story<TestTeaser>().WithSlug("teaser")
            .ResolveLinks(LinkResolution.Url).LoadAsync();

        Assert.Single(handler.Requests);
        Assert.NotNull(story);
        var link = story.Content.Cta;
        Assert.NotNull(link);
        Assert.Equal("story", link.LinkType);
        Assert.Equal(linkId, link.Id);
        Assert.Equal(expectedHref, link.Href);
        Assert.Equal(expectedHref, link.ResolvedUrl);
        Assert.Equal("/cached", link.CachedUrl);
        Assert.Equal("/original", link.Url);
    }

    [Fact]
    public async Task RawContentCanBeRetrievedWithoutAConsumerModel()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = new StoryblokClient(http, Options.Create(new StoryblokOptions { AccessToken = "fake-token" }));

        var story = await client.Story<JsonObject>().WithId(3000000003L).LoadAsync();

        Assert.NotNull(story);
        Assert.Equal(3000000003L, story.Id);
        Assert.Equal("hero", (string?)story.Content["body"]![0]!["component"]);
        Assert.EndsWith("/stories/3000000003", Assert.Single(handler.Requests).Uri.AbsolutePath);
    }

    [Fact]
    public async Task DirectClientCallRejectsInvalidQueryBeforeSendingRequest()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = new StoryQuery { Identifier = "news/../home" };

        await Assert.ThrowsAsync<ArgumentException>(() => client.GetStoryAsync<TestPage>(query));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task DirectClientCallRejectsNumericIdWithTrailingNulBeforeSendingRequest()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = new StoryQuery
        {
            Identifier = "123\u0000",
            FindBy = StoryFindBy.Id
        };

        await Assert.ThrowsAsync<ArgumentException>(() => client.GetStoryAsync<TestPage>(query));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void FluentClientCallRejectsInvalidQueryBeforeSendingRequest()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var builder = client.Story<TestPage>().WithUuid(Guid.Empty);

        Assert.Throws<ArgumentException>(() => { _ = builder.LoadAsync(); });

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(" 12345678-1234-4abc-8def-123456789abc")]
    [InlineData("12345678-1234-4abc-8def-123456789abc ")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task DirectClientCallRejectsInvalidUuidBeforeSendingRequest(string identifier)
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = new StoryQuery { Identifier = identifier, FindBy = StoryFindBy.Uuid };

        await Assert.ThrowsAsync<ArgumentException>(() => client.GetStoryAsync<TestPage>(query));

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("12345678-1234-4abc-8def-123456789abc")]
    [InlineData("12345678-1234-4ABC-8DEF-123456789ABC")]
    public async Task DirectClientCallAcceptsCanonicalUuidInEitherCase(string identifier)
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = new StoryQuery { Identifier = identifier, FindBy = StoryFindBy.Uuid };

        var story = await client.GetStoryAsync<TestPage>(query);

        var request = Assert.Single(handler.Requests);
        Assert.Equal($"/v2/cdn/stories/{identifier}", request.Uri.AbsolutePath);
        Assert.Equal("uuid", QueryParameters.Decode(request.Uri.Query)["find_by"]);
        Assert.NotNull(story);
        Assert.Equal("home", story.FullSlug);
    }

    [Fact]
    public async Task FluentClientCallSendsGuidInCanonicalUuidFormat()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var uuid = Guid.Parse("12345678-1234-4ABC-8DEF-123456789ABC");

        var story = await client.Story<TestPage>().WithUuid(uuid).LoadAsync();

        var request = Assert.Single(handler.Requests);
        Assert.Equal("/v2/cdn/stories/12345678-1234-4abc-8def-123456789abc", request.Uri.AbsolutePath);
        Assert.Equal("uuid", QueryParameters.Decode(request.Uri.Query)["find_by"]);
        Assert.NotNull(story);
        Assert.Equal("home", story.FullSlug);
    }

    [Fact]
    public async Task DirectClientCallRetrievesAndDeserializesStoryForValidQuery()
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = new StoryQuery { Identifier = "home" };

        var story = await client.GetStoryAsync<TestPage>(query);

        Assert.EndsWith("/stories/home", Assert.Single(handler.Requests).Uri.AbsolutePath);
        Assert.NotNull(story);
        Assert.Equal("home", story.FullSlug);
        Assert.Collection(story.Content.Body,
            block => Assert.Equal("Welcome", Assert.IsType<TestHero>(block).Headline),
            block => Assert.Equal("Featured", Assert.IsType<TestTeaser>(block).Headline));
    }

    [Fact]
    public async Task NotFoundReturnsNullEvenWhenResponseIsNotJson()
    {
        using var handler = new StubHttpHandler("not JSON", HttpStatusCode.NotFound);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var story = await client.Story<TestPage>().WithSlug("missing").LoadAsync();

        Assert.Null(story);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task FailedResponsePreservesStatusCode(HttpStatusCode status)
    {
        using var handler = new StubHttpHandler("not JSON", status);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.Story<TestPage>().WithSlug("home").LoadAsync());

        Assert.Equal(status, exception.StatusCode);
    }

    [Theory]
    [InlineData("{broken")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"story":{"id":3000000000}}""")]
    [InlineData("""{"story":null}""")]
    [InlineData("""{"story":[]}""")]
    [InlineData("""{"story":{"content":[]}}""")]
    [InlineData("""{"story":{"content":"text"}}""")]
    [InlineData("""{"story":{"content":null}}""")]
    [InlineData("""{"story":null,"links":[{"uuid":"00000000-0000-4000-8000-000000000021","url":"/products"}]}""")]
    public async Task InvalidOrIncompleteResponseThrowsJsonException(string json)
    {
        using var handler = new StubHttpHandler(json);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        await Assert.ThrowsAnyAsync<JsonException>(
            () => client.Story<TestPage>().WithSlug("home").LoadAsync());
    }

    [Theory]
    [InlineData("""{"story":{"content":{}},"cv":1,"cv":2}""")]
    [InlineData("""{"story":{"name":"Home","name":"Other","content":{}}}""")]
    [InlineData("""{"story":{"content":{"component":"page","component":"other"}}}""")]
    [InlineData("""{"story":{"content":{"component":"page","body":[{"component":"hero","headline":"First","headline":"Second"}]}}}""")]
    [InlineData("""
        {
          "story":{"content":{"component":"page"}},
          "rels":[{"uuid":"00000000-0000-4000-8000-000000000021",
                   "content":{"component":"page","title":"First","title":"Second"}}]
        }
        """)]
    [InlineData("""
        {
          "story":{"content":{"component":"page"}},
          "links":[{"uuid":"00000000-0000-4000-8000-000000000021",
                    "url":"/first","url":"/second"}]
        }
        """)]
    public async Task DuplicateJsonPropertiesAreRejectedDuringResponseParsing(string json)
    {
        using var handler = new StubHttpHandler(json);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        // Raw content and no requested relations leave unreferenced relation content unused.
        await Assert.ThrowsAnyAsync<JsonException>(
            () => client.Story<JsonObject>().WithSlug("home").LoadAsync());

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CancelingCallerTokenCancelsTheTransportAndTheClientTask()
    {
        var handlerEntered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new StubHttpHandler(async token =>
        {
            handlerEntered.SetResult(token);
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            throw new InvalidOperationException("Expected cancellation.");
        });
        using var http = CreateTransport(handler);
        using var cancellation = new CancellationTokenSource();
        var client = CreateClient(http);

        var load = client.Story<TestPage>().WithSlug("home").LoadAsync(cancellation.Token);
        var transportToken = await handlerEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => load.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(transportToken.IsCancellationRequested);
        Assert.True(load.IsCanceled);
        Assert.Single(handler.Requests);
    }

    private static HttpClient CreateTransport(StubHttpHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://delivery.example.test/v2/cdn/") };

    private static StoryblokClient CreateClient(HttpClient http)
    {
        var options = new StoryblokOptions { AccessToken = "fake-token" };
        TestComponentRegistration.RegisterPageComponents(options);
        return new StoryblokClient(http, Options.Create(options));
    }

    private static void AssertDestination(TestNavigationItem item, string label, string destination, string cached)
    {
        Assert.Equal(label, item.Label);
        Assert.NotNull(item.Link);
        Assert.Equal(destination, item.Link.ResolvedUrl);
        Assert.Equal(destination, item.Link.Href);
        Assert.Equal(cached, item.Link.CachedUrl);
        Assert.Equal("", item.Link.Url);
    }
}
