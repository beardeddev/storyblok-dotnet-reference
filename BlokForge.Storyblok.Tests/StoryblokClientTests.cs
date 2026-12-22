using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using BlokForge.Storyblok.Models;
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
                AssertDestination(products, "Products", "/products", "old/destination-21", anchor: "overview", href: "/products#overview");
                var widgets = Assert.Single(products.Children);
                AssertDestination(widgets, "Widgets", "/products/widgets", "old/destination-22", anchor: "overview", href: "/products/widgets#overview");
                var specs = Assert.Single(widgets.Children);
                AssertDestination(specs, "Specs", "/products/widgets/specs", "old/destination-23", anchor: "overview", href: "/products/widgets/specs#overview");
                Assert.Empty(specs.Children);
            },
            allProducts =>
            {
                AssertDestination(allProducts, "All products", "/products", "old/destination-21", anchor: "overview", href: "/products#overview");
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
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PublicClientMergesAssetMetadataOnlyWhenRequested(bool collection, bool enabled)
    {
        var response = JsonNode.Parse(TestResponses.Read("home"))!.AsObject();
        var first = response["story"]!;
        first["content"]!["body"]![0]!["image"]!["meta_data"] =
            JsonNode.Parse("""{"alt":"Inline metadata alt"}""");
        response["assets"] = JsonNode.Parse("""
            [{"id":3000000100,"meta_data":{"alt":"Catalog alt","custom_license":"CC BY"}}]
            """);
        if (collection)
        {
            var firstStory = first.DeepClone();
            var secondStory = first.DeepClone();
            secondStory["id"] = 3_000_000_004;
            secondStory["uuid"] = "00000000-0000-4000-8000-000000000004";
            response.Remove("story");
            response["stories"] = new JsonArray(firstStory, secondStory);
        }

        using var handler = CreateCollectionHandler(response.ToJsonString(), total: ["2"], perPage: ["25"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        IReadOnlyList<TestPage> pages;
        if (collection)
        {
            var result = await client.Stories<TestPage>().ResolveAssets(enabled).LoadAsync();
            pages = result.Stories.Select(story => story.Content).ToArray();
        }
        else
        {
            var story = await client.Story<TestPage>().WithSlug("home").ResolveAssets(enabled).LoadAsync();
            Assert.NotNull(story);
            pages = [story.Content];
        }

        var request = Assert.Single(handler.Requests);
        Assert.Equal(enabled ? "1" : null, QueryParameters.Decode(request.Uri.Query).GetValueOrDefault("resolve_assets"));
        Assert.Equal(collection ? 2 : 1, pages.Count);
        Assert.All(pages, page =>
        {
            var image = Assert.IsType<TestHero>(page.Body[0]).Image;
            Assert.NotNull(image);
            Assert.Equal("Mountain sunrise", image.Alt);
            Assert.Equal("https://assets.example.test/hero.jpg", image.Filename);
            Assert.NotNull(image.Metadata);
            Assert.Equal("Inline metadata alt", image.Metadata["alt"].GetString());
            if (enabled)
            {
                Assert.Equal("CC BY", image.Metadata["custom_license"].GetString());
            }
            else
            {
                Assert.DoesNotContain("custom_license", image.Metadata.Keys);
            }
        });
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
    [InlineData("""{"story":{"content":{}},"Story":{"content":{}}}""")]
    [InlineData("""{"story":{"content":{"component":"page","body":[{"component":"hero","headline":"First","Headline":"Second"}]}}}""")]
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

    [Theory]
    [InlineData("2025-04-04 09:33", "2025-04-04 09:33", true)]
    [InlineData("2025-04-04T09:33:00Z", "2025-04-04T09:33:00Z", true)]
    [InlineData("2025-04-04 09:33", "", false)]
    [InlineData("2025-04-04 09:33", null, false)]
    public async Task PublicClientReadsStoryblokAndIsoDatesAndOptionalEmptyValues(
        string startsAt, string? endsAt, bool hasEnd)
    {
        var json = JsonSerializer.Serialize(new
        {
            story = new { content = new { component = "page", starts_at = startsAt, ends_at = endsAt } }
        });
        using var handler = new StubHttpHandler(json);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var story = await client.Story<TestDatedPage>().WithSlug("home").LoadAsync();

        var expected = new DateTime(2025, 4, 4, 9, 33, 0, DateTimeKind.Utc);
        Assert.NotNull(story);
        Assert.Equal(expected, story.Content.StartsAt);
        Assert.Equal(DateTimeKind.Utc, story.Content.StartsAt.Kind);
        Assert.Equal(hasEnd ? expected : (DateTime?)null, story.Content.EndsAt);
        if (hasEnd)
        {
            Assert.Equal(DateTimeKind.Utc, story.Content.EndsAt!.Value.Kind);
        }
    }

    [Theory]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("not a date", null)]
    [InlineData("2025-04-04 09:33", "2025-02-30 09:33")]
    public async Task PublicClientRejectsInvalidAndNonNullableEmptyDates(string? startsAt, string? endsAt)
    {
        var json = JsonSerializer.Serialize(new
        {
            story = new { content = new { component = "page", starts_at = startsAt, ends_at = endsAt } }
        });
        using var handler = new StubHttpHandler(json);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        await Assert.ThrowsAnyAsync<JsonException>(
            () => client.Story<TestDatedPage>().WithSlug("home").LoadAsync());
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

    [Fact]
    public async Task CollectionRetrievalPreservesTypedStoryOrderAndPaginationMetadata()
    {
        const string json = """
            {
              "stories": [
                {"id":3000000001,"slug":"first","content":{"component":"teaser","headline":"First"}},
                {"id":3000000002,"slug":"second","content":{"component":"teaser","headline":"Second"}}
              ]
            }
            """;
        using var handler = CreateCollectionHandler(json, total: ["12"], perPage: ["4"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var collection = await client.Stories<TestTeaser>().WithPage(3).WithPageSize(5).LoadAsync();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/v2/cdn/stories", request.Uri.AbsolutePath);
        var parameters = QueryParameters.Decode(request.Uri.Query);
        Assert.Equal("3", parameters["page"]);
        Assert.Equal("5", parameters["per_page"]);
        Assert.Equal(12, collection.Total);
        Assert.Equal(3, collection.Page);
        Assert.Equal(4, collection.PageSize);
        Assert.Collection(collection.Stories,
            story =>
            {
                Assert.Equal(3_000_000_001L, story.Id);
                Assert.Equal("first", story.Slug);
                Assert.Equal("First", story.Content.Headline);
            },
            story =>
            {
                Assert.Equal(3_000_000_002L, story.Id);
                Assert.Equal("second", story.Slug);
                Assert.Equal("Second", story.Content.Headline);
            });
    }

    [Fact]
    public async Task CollectionRetrievalDeserializesDifferentComponentTypesThroughBaseType()
    {
        const string json = """
            {
              "stories": [
                {"content":{"component":"hero","headline":"Featured"}},
                {"content":{"component":"teaser","headline":"Read more"}}
              ]
            }
            """;
        using var handler = CreateCollectionHandler(json, total: ["2"], perPage: ["25"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var collection = await client.GetStoriesAsync<Component>(new StoriesQuery());

        Assert.Collection(collection.Stories,
            story => Assert.Equal("Featured", Assert.IsType<TestHero>(story.Content).Headline),
            story => Assert.Equal("Read more", Assert.IsType<TestTeaser>(story.Content).Headline));
    }

    [Fact]
    public async Task CollectionResolvesSharedRelationsAndLinksWithSortingFilteringAndPagination()
    {
        var response = JsonNode.Parse(TestResponses.Read("settings"))!.AsObject();
        var first = response["story"]!.DeepClone();
        var second = first.DeepClone();
        second["uuid"] = "00000000-0000-4000-8000-000000000003";
        var items = response["rels"]![0]!["content"]!["items"]!;
        items[0]!["image"] = JsonNode.Parse("""{"fieldtype":"asset","id":701}""");
        response["assets"] = JsonNode.Parse("""[{"id":701,"meta_data":{"title":"Navigation image"}}]""");
        first["content"]!["featured_link"] = items[0]!["link"]!.DeepClone();
        second["content"]!["featured_link"] = items[0]!["children"]![0]!["link"]!.DeepClone();
        response.Remove("story");
        response["stories"] = new JsonArray(first, second);
        using var handler = CreateCollectionHandler(response.ToJsonString(), total: ["5"], perPage: ["2"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var collection = await client.Stories<JsonObject>()
            .WithPage(2).WithPageSize(2)
            .SortBy("name", SortDirection.Descending)
            .Where("main_navigation", FilterOperator.Is, "not_empty")
            .ResolveRelations("settings.main_navigation")
            .ResolveLinks()
            .ResolveLinksInRelations()
            .ResolveAssets()
            .LoadAsync();

        var request = Assert.Single(handler.Requests);
        var parameters = QueryParameters.Decode(request.Uri.Query);
        Assert.Equal("2", parameters["page"]);
        Assert.Equal("2", parameters["per_page"]);
        Assert.Equal("name:desc", parameters["sort_by"]);
        Assert.Equal("not_empty", parameters["filter_query[main_navigation][is]"]);
        Assert.Equal("settings.main_navigation", parameters["resolve_relations"]);
        Assert.Equal("url", parameters["resolve_links"]);
        Assert.Equal("1", parameters["resolve_links_in_relations"]);
        Assert.Equal(5, collection.Total);
        Assert.Equal(2, collection.Page);
        Assert.Equal(2, collection.PageSize);
        Assert.Equal(2, collection.Stories.Count);
        var firstContent = collection.Stories[0].Content;
        var secondContent = collection.Stories[1].Content;
        Assert.Equal("/products", (string?)firstContent["featured_link"]!["resolved_url"]);
        Assert.Equal("/products/widgets", (string?)secondContent["featured_link"]!["resolved_url"]);
        var firstNav = Assert.IsType<JsonObject>(firstContent["main_navigation"]);
        var secondNav = Assert.IsType<JsonObject>(secondContent["main_navigation"]);
        Assert.Equal("navigation", (string?)firstNav["component"]);
        Assert.Equal("navigation", (string?)secondNav["component"]);
        var firstItem = Assert.IsType<JsonObject>(firstNav["items"]![0]);
        var secondItem = Assert.IsType<JsonObject>(secondNav["items"]![0]);
        Assert.Equal("/products", (string?)firstItem["link"]!["resolved_url"]);
        Assert.Equal("/products", (string?)secondItem["link"]!["resolved_url"]);
        Assert.Equal("Navigation image", (string?)firstItem["image"]!["meta_data"]!["title"]);
        Assert.Equal("Navigation image", (string?)secondItem["image"]!["meta_data"]!["title"]);
        Assert.NotSame(firstNav, secondNav);
        Assert.NotSame(firstItem, secondItem);
        firstItem["label"] = "Changed";
        Assert.Equal("Products", (string?)secondItem["label"]);
    }

    [Fact]
    public async Task CollectionTracksCircularRelationsIndependentlyForEachRootStory()
    {
        const string first = "00000000-0000-4000-8000-000000000001";
        const string second = "00000000-0000-4000-8000-000000000002";
        var json = $$$"""
            {
              "stories": [
                {"uuid":"{{{first}}}","content":{"component":"page","title":"First","related":"{{{second}}}"}},
                {"uuid":"{{{second}}}","content":{"component":"page","title":"Second","related":"{{{first}}}"}}
              ],
              "rels": [
                {"uuid":"{{{first}}}","content":{"component":"page","title":"First","related":"{{{second}}}"}},
                {"uuid":"{{{second}}}","content":{"component":"page","title":"Second","related":"{{{first}}}"}}
              ]
            }
            """;
        using var handler = CreateCollectionHandler(json, total: ["2"], perPage: ["25"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var collection = await client.Stories<JsonObject>().ResolveRelations("page.related").LoadAsync();

        Assert.Collection(collection.Stories,
            story =>
            {
                Assert.Equal(Guid.Parse(first), story.Uuid);
                var related = Assert.IsType<JsonObject>(story.Content["related"]);
                Assert.Equal("Second", (string?)related["title"]);
                Assert.Null(related["related"]);
            },
            story =>
            {
                Assert.Equal(Guid.Parse(second), story.Uuid);
                var related = Assert.IsType<JsonObject>(story.Content["related"]);
                Assert.Equal("First", (string?)related["title"]);
                Assert.Null(related["related"]);
            });
    }

    [Fact]
    public async Task CollectionRemovesSuppliedResolvedUrlsFromUnmatchedStoryLinks()
    {
        const string json = """
            {
              "stories": [
                {"content":{"component":"teaser","cta":{
                  "fieldtype":"multilink","linktype":"story","id":"00000000-0000-4000-8000-000000000021",
                  "resolved_url":"/unverified","cached_url":"/cached"
                }}},
                {"content":{"component":"teaser","cta":{
                  "linktype":"story","id":"00000000-0000-4000-8000-000000000021",
                  "resolved_url":"/unverified","cached_url":"/cached"
                }}}
              ],
              "links":[{"uuid":"00000000-0000-4000-8000-000000000022","url":"/unrelated"}]
            }
            """;
        using var handler = CreateCollectionHandler(json, total: ["2"], perPage: ["25"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var collection = await client.Stories<JsonObject>().ResolveLinks().LoadAsync();

        Assert.Equal(2, collection.Stories.Count);
        Assert.All(collection.Stories, story =>
        {
            var link = Assert.IsType<JsonObject>(story.Content["cta"]);
            Assert.False(link.ContainsKey("resolved_url"));
            Assert.Equal("/cached", (string?)link["cached_url"]);
        });
    }

    [Fact]
    public async Task EmptyCollectionRetainsPaginationMetadata()
    {
        using var handler = CreateCollectionHandler("""{"stories":[]}""", total: ["0"], perPage: ["1"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var collection = await client.Stories<TestPage>().WithPage(2).WithPageSize(1).LoadAsync();

        Assert.Empty(collection.Stories);
        Assert.Equal(0, collection.Total);
        Assert.Equal(2, collection.Page);
        Assert.Equal(1, collection.PageSize);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"stories":null}""")]
    [InlineData("""{"stories":{}}""")]
    [InlineData("""{"stories":[null]}""")]
    [InlineData("""{"stories":[42]}""")]
    [InlineData("""{"stories":[{"content":{"component":"page"}},{}]}""")]
    [InlineData("""{"stories":[{"content":null}]}""")]
    [InlineData("""{"stories":[{"content":[]}]}""")]
    public async Task CollectionRetrievalRejectsMalformedCollectionShape(string json)
    {
        using var handler = CreateCollectionHandler(json, total: ["1"], perPage: ["25"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        await Assert.ThrowsAnyAsync<JsonException>(() => client.GetStoriesAsync<TestPage>(new StoriesQuery()));
    }

    [Theory]
    [InlineData("total", null)]
    [InlineData("total", new string[] { "-1" })]
    [InlineData("total", new string[] { "2147483648" })]
    [InlineData("total", new string[] { "2", "3" })]
    [InlineData("per_page", null)]
    [InlineData("per_page", new string[] { "0" })]
    [InlineData("per_page", new string[] { "invalid" })]
    [InlineData("per_page", new string[] { "25", "25" })]
    public async Task CollectionRetrievalRejectsMissingOrInvalidPaginationHeader(string header, string[]? values)
    {
        using var handler = CreateCollectionHandler(
            """{"stories":[]}""",
            total: header == "total" ? values : ["0"],
            perPage: header == "per_page" ? values : ["25"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var exception = await Assert.ThrowsAsync<InvalidDataException>(
            () => client.GetStoriesAsync<TestPage>(new StoriesQuery()));

        Assert.Contains($"'{header}'", exception.Message);
    }

    [Theory]
    [InlineData(StoryVersion.Published, 0, 25, nameof(StoriesQuery.Page))]
    [InlineData(StoryVersion.Published, 1, 101, nameof(StoriesQuery.PageSize))]
    [InlineData((StoryVersion)99, 1, 25, nameof(StoriesQuery.Version))]
    public async Task DirectCollectionCallRejectsInvalidQueryBeforeSendingRequest(
        StoryVersion version, int page, int pageSize, string property)
    {
        using var handler = new StubHttpHandler("""{"stories":[]}""");
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = new StoriesQuery { Version = version, Page = page, PageSize = pageSize };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(property, () => client.GetStoriesAsync<TestPage>(query));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void FluentCollectionCallRejectsInvalidQueryBeforeSendingRequest()
    {
        using var handler = new StubHttpHandler("""{"stories":[]}""");
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var builder = client.Stories<TestPage>().WithPageSize(0);

        Assert.Throws<ArgumentOutOfRangeException>(nameof(StoriesQuery.PageSize), () => { _ = builder.LoadAsync(); });

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DirectCollectionCallRejectsInvalidSortingOrFilteringBeforeSendingRequest(bool invalidSort)
    {
        using var handler = new StubHttpHandler("""{"stories":[]}""");
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = invalidSort
            ? new StoriesQuery { SortBy = [new("name:desc")] }
            : new StoriesQuery { Filters = [new("featured", FilterOperator.Is, ["yes"])] };

        await Assert.ThrowsAsync<ArgumentException>(() => client.GetStoriesAsync<TestPage>(query));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void FluentCollectionCallRejectsDuplicateFiltersBeforeSendingRequest()
    {
        using var handler = new StubHttpHandler("""{"stories":[]}""");
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var builder = client.Stories<TestPage>()
            .Where("category", FilterOperator.In, "news")
            .Where("category", FilterOperator.In, "features");

        Assert.Throws<ArgumentException>(() => { _ = builder.LoadAsync(); });

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task DirectCollectionCallRejectsConflictingBatchIdentifiersBeforeSendingRequest()
    {
        using var handler = new StubHttpHandler("""{"stories":[]}""");
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        var query = new StoriesQuery
        {
            Ids = [1],
            Uuids = [Guid.Parse("00000000-0000-4000-8000-000000000001")]
        };

        await Assert.ThrowsAsync<ArgumentException>("query", () => client.GetStoriesAsync<TestPage>(query));

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(false, 1_717_516_800L)]
    [InlineData(false, 0L)]
    [InlineData(true, 1_717_516_800L)]
    [InlineData(true, 0L)]
    public async Task OverflowFetchPreservesRequestContextAndResolvesLinksReportedByFetchedRelations(
        bool collection, long responseCacheVersion)
    {
        const long requestedCacheVersion = 1_717_515_000;
        var response = JsonNode.Parse(TestResponses.Read("settings"))!.AsObject();
        var root = response["story"]!.DeepClone();
        var relation = response["rels"]![0]!.DeepClone();
        var uuid = (string)relation["uuid"]!;
        var product = relation["content"]!["items"]![0]!;
        product["image"] = JsonNode.Parse("""{"fieldtype":"asset","id":701}""");
        product["children"]![0]!["image"] = JsonNode.Parse("""{"fieldtype":"asset","id":702}""");
        response["assets"] = JsonNode.Parse("""[{"id":701,"meta_data":{"title":"Primary metadata"}}]""");
        var inlineLinks = response["links"]!.AsArray();
        var fetchedLinks = new JsonArray(inlineLinks[0]!.DeepClone());
        var specsUuid = (string)inlineLinks[2]!["uuid"]!;
        inlineLinks.RemoveAt(2);
        inlineLinks.RemoveAt(0);
        response.Remove("rels");
        response["rel_uuids"] = new JsonArray(JsonValue.Create(uuid));
        response["cv"] = responseCacheVersion;
        if (collection)
        {
            response.Remove("story");
            var second = root.DeepClone();
            second["id"] = 3_000_000_003;
            second["uuid"] = "00000000-0000-4000-8000-000000000003";
            response["stories"] = new JsonArray(root, second);
        }

        var fetched = new JsonObject
        {
            ["stories"] = new JsonArray(relation),
            ["links"] = fetchedLinks,
            ["assets"] = JsonNode.Parse("""[{"id":702,"meta_data":{"title":"Overflow metadata"}}]"""),
            ["link_uuids"] = new JsonArray(JsonValue.Create(specsUuid))
        };
        var fetchedDestinations = JsonSerializer.Serialize(new
        {
            stories = new[] { new { uuid = specsUuid, path = "/products/widgets/specs", content = new { component = "page" } } }
        });
        Queue<string> payloads = new([response.ToJsonString(), fetched.ToJsonString(), fetchedDestinations]);
        using var handler = new StubHttpHandler(_ =>
            Task.FromResult(CreateResponse(payloads.Dequeue(), total: [collection ? "2" : "1"], perPage: ["25"])));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        IReadOnlyList<TestSiteSettings> contents;
        if (collection)
        {
            var stories = await client.Stories<TestSiteSettings>()
                .WithVersion(StoryVersion.Draft).WithLanguage("es-co").WithFallbackLanguage("es_co")
                .FromRelease("42").WithCacheVersion(requestedCacheVersion)
                .ResolveRelations("settings.main_navigation", "settings.footer_navigation").ResolveLinks()
                .WithResolveLinksLevel(2).ResolveLinksInRelations().ResolveAssets().LoadAsync();
            contents = stories.Stories.Select(story => story.Content).ToArray();
        }
        else
        {
            var story = await client.Story<TestSiteSettings>().WithSlug("_system/_settings")
                .WithVersion(StoryVersion.Draft).WithLanguage("es-co").WithFallbackLanguage("es_co")
                .FromRelease("42").WithCacheVersion(requestedCacheVersion)
                .ResolveRelations("settings.main_navigation", "settings.footer_navigation").ResolveLinks()
                .WithResolveLinksLevel(2).ResolveLinksInRelations().ResolveAssets().LoadAsync();
            Assert.NotNull(story);
            contents = [story.Content];
        }

        Assert.Equal(3, handler.Requests.Count);
        foreach (var request in handler.Requests.Skip(1))
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/v2/cdn/stories", request.Uri.AbsolutePath);
            var parameters = QueryParameters.Decode(request.Uri.Query);
            Assert.Equal("1", parameters["per_page"]);
            Assert.Equal("draft", parameters["version"]);
            Assert.Equal("es-co", parameters["language"]);
            Assert.Equal("es_co", parameters["fallback_lang"]);
            Assert.Equal("42", parameters["from_release"]);
            Assert.Equal(responseCacheVersion > 0 ? "1717516800" : "1717515000", parameters["cv"]);
        }

        var relationParameters = QueryParameters.Decode(handler.Requests[1].Uri.Query);
        Assert.Equal(uuid, relationParameters["by_uuids"]);
        Assert.Equal("url", relationParameters["resolve_links"]);
        Assert.Equal("2", relationParameters["resolve_links_level"]);
        Assert.Equal("1", relationParameters["resolve_assets"]);
        var linkParameters = QueryParameters.Decode(handler.Requests[2].Uri.Query);
        Assert.Equal(specsUuid, linkParameters["by_uuids"]);
        Assert.DoesNotContain("resolve_links", linkParameters.Keys);
        Assert.DoesNotContain("resolve_assets", linkParameters.Keys);
        Assert.Equal(collection ? 2 : 1, contents.Count);
        Assert.All(contents, content =>
        {
            var navigation = Assert.IsType<TestNavigation>(content.MainNavigation);
            var products = navigation.Items[0];
            AssertDestination(products, "Products", "/products", "old/destination-21",
                anchor: "overview", href: "/products#overview");
            Assert.Equal("Primary metadata", products.Image?.Metadata?["title"].GetString());
            var widgets = Assert.Single(products.Children);
            Assert.Equal("Overflow metadata", widgets.Image?.Metadata?["title"].GetString());
            AssertDestination(widgets, "Widgets", "/products/widgets", "old/destination-22",
                anchor: "overview", href: "/products/widgets#overview");
            AssertDestination(Assert.Single(widgets.Children), "Specs", "/products/widgets/specs", "old/destination-23",
                anchor: "overview", href: "/products/widgets/specs#overview");
            Assert.Null(content.FooterNavigation);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NestedRelationOverflowStopsAfterTwoPassesAndEnrichesAssets(bool collection)
    {
        const string first = "00000000-0000-4000-8000-000000000011";
        const string inline = "00000000-0000-4000-8000-000000000012";
        const string overflow = "00000000-0000-4000-8000-000000000013";
        const string missing = "00000000-0000-4000-8000-000000000014";
        const string thirdLevel = "00000000-0000-4000-8000-000000000015";
        var root = JsonNode.Parse($$$"""
            {"content":{"component":"page","related":["{{{first}}}","{{{missing}}}"]}}
            """)!;
        var primary = new JsonObject
        {
            ["cv"] = 1717516800L,
            ["rel_uuids"] = new JsonArray(JsonValue.Create(first), JsonValue.Create(missing), JsonValue.Create(first))
        };
        if (collection)
        {
            primary["stories"] = new JsonArray(root);
        }
        else
        {
            primary["story"] = root;
        }

        var firstPass = $$$$"""
            {
              "stories":[
                {"uuid":"{{{{first}}}}","content":{"component":"page","related":["{{{{inline}}}}","{{{{overflow}}}}","{{{{missing}}}}"]}}
              ],
              "rels":[
                {"uuid":"{{{{inline}}}}","content":{"component":"page","title":"Inline","related":"{{{{thirdLevel}}}}","image":{"id":701,"fieldtype":"asset"}}}
              ],
              "rel_uuids":["{{{{inline}}}}","{{{{overflow}}}}","{{{{overflow}}}}","{{{{missing}}}}","{{{{first}}}}"],
              "assets":[{"id":701,"meta_data":{"title":"First pass metadata"}}]
            }
            """;
        var secondPass = $$$$"""
            {
              "stories":[
                {"uuid":"{{{{overflow}}}}","content":{"component":"page","title":"Fetched","related":"{{{{thirdLevel}}}}","image":{"id":702,"fieldtype":"asset"}}}
              ],
              "rel_uuids":["{{{{thirdLevel}}}}"],
              "assets":[{"id":702,"meta_data":{"title":"Second pass metadata"}}]
            }
            """;
        Queue<string> payloads = new([primary.ToJsonString(), firstPass, secondPass]);
        using var handler = new StubHttpHandler(_ =>
            Task.FromResult(CreateResponse(payloads.Dequeue(), total: ["1"], perPage: ["25"])));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        JsonObject content;
        if (collection)
        {
            var result = await client.Stories<JsonObject>()
                .WithVersion(StoryVersion.Draft).WithLanguage("es-co").WithFallbackLanguage("es_co")
                .FromRelease("42").WithCacheVersion(1_717_515_000)
                .ResolveRelations("page.related").WithResolveLevel(2).ResolveAssets().LoadAsync();
            content = Assert.Single(result.Stories).Content;
        }
        else
        {
            var result = await client.Story<JsonObject>().WithSlug("home")
                .WithVersion(StoryVersion.Draft).WithLanguage("es-co").WithFallbackLanguage("es_co")
                .FromRelease("42").WithCacheVersion(1_717_515_000)
                .ResolveRelations("page.related").WithResolveLevel(2).ResolveAssets().LoadAsync();
            Assert.NotNull(result);
            content = result.Content;
        }

        Assert.Equal(3, handler.Requests.Count);
        var firstRequest = QueryParameters.Decode(handler.Requests[1].Uri.Query);
        var secondRequest = QueryParameters.Decode(handler.Requests[2].Uri.Query);
        Assert.Equal($"{first},{missing}", firstRequest["by_uuids"]);
        Assert.Equal("page.related", firstRequest["resolve_relations"]);
        Assert.Equal("2", firstRequest["resolve_level"]);
        Assert.Equal(overflow, secondRequest["by_uuids"]);
        Assert.DoesNotContain("resolve_relations", secondRequest.Keys);
        Assert.DoesNotContain("resolve_level", secondRequest.Keys);
        Assert.All(new[] { firstRequest, secondRequest }, parameters =>
        {
            Assert.Equal("draft", parameters["version"]);
            Assert.Equal("es-co", parameters["language"]);
            Assert.Equal("es_co", parameters["fallback_lang"]);
            Assert.Equal("42", parameters["from_release"]);
            Assert.Equal("1717516800", parameters["cv"]);
            Assert.Equal("1", parameters["resolve_assets"]);
        });

        var rootRelations = Assert.IsType<JsonArray>(content["related"]);
        Assert.Equal(2, rootRelations.Count);
        Assert.Null(rootRelations[1]);
        var nested = Assert.IsType<JsonArray>(rootRelations[0]!["related"]);
        Assert.Collection(nested,
            node =>
            {
                Assert.Equal("Inline", (string?)node!["title"]);
                Assert.Equal("First pass metadata", (string?)node["image"]!["meta_data"]!["title"]);
                Assert.Null(node["related"]);
            },
            node =>
            {
                Assert.Equal("Fetched", (string?)node!["title"]);
                Assert.Equal("Second pass metadata", (string?)node["image"]!["meta_data"]!["title"]);
                Assert.Null(node["related"]);
            },
            node => Assert.Null(node));
    }

    [Fact]
    public async Task OverflowFetchBatchesFiftyOneMissingUuidsAndSkipsDuplicatesAndInlineRelations()
    {
        var uuids = Enumerable.Range(1, 51)
            .Select(index => Guid.Parse($"00000000-0000-4000-8000-{index:D12}"))
            .ToArray();
        var inlineUuid = Guid.Parse("00000000-0000-4000-8000-000000000052");
        var references = uuids.Append(inlineUuid).ToArray();
        var primary = JsonSerializer.Serialize(new
        {
            story = new { content = new { component = "page", authors = references } },
            rels = new[] { new { uuid = inlineUuid, content = new { name = "Inline" } } },
            rel_uuids = references.Append(uuids[0]).Append(inlineUuid)
        });
        var firstBatch = JsonSerializer.Serialize(new
        {
            // The first requested author is unavailable.
            stories = uuids[1..50].Select(uuid => new { uuid, content = new { name = uuid.ToString() } })
        });
        var lastBatch = JsonSerializer.Serialize(new
        {
            stories = new[] { new { uuid = uuids[50], content = new { name = "Last batch" } } }
        });
        Queue<string> payloads = new([primary, firstBatch, lastBatch]);
        using var handler = new StubHttpHandler(_ => Task.FromResult(CreateResponse(payloads.Dequeue())));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var story = await client.Story<JsonObject>().WithSlug("home")
            .ResolveRelations("page.authors").ResolveLinks().LoadAsync();

        Assert.Equal(3, handler.Requests.Count);
        var firstParameters = QueryParameters.Decode(handler.Requests[1].Uri.Query);
        var lastParameters = QueryParameters.Decode(handler.Requests[2].Uri.Query);
        Assert.Equal(uuids[..50], firstParameters["by_uuids"].Split(',').Select(Guid.Parse).ToArray());
        Assert.Equal("50", firstParameters["per_page"]);
        Assert.Equal(uuids[50].ToString(), lastParameters["by_uuids"]);
        Assert.Equal("1", lastParameters["per_page"]);
        Assert.DoesNotContain("resolve_links", firstParameters.Keys);
        Assert.NotNull(story);
        var authors = Assert.IsType<JsonArray>(story.Content["authors"]);
        Assert.Equal(references.Length, authors.Count);
        Assert.Null(authors[0]);
        for (var index = 1; index < 50; index++)
        {
            Assert.Equal(uuids[index].ToString(), (string?)authors[index]!["name"]);
        }

        Assert.Equal("Last batch", (string?)authors[50]!["name"]);
        Assert.Equal("Inline", (string?)authors[51]!["name"]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task OverflowFetchSkipsSecondaryRequestsWithoutOverflowUuidsOrRequestedRelations(
        bool collection, bool resolveRelations)
    {
        const string uuid = "00000000-0000-4000-8000-000000000021";
        var root = JsonNode.Parse($$"""
            { "content": { "component": "page", "author": "{{uuid}}" } }
            """)!;
        var response = new JsonObject();
        if (collection)
        {
            response["stories"] = new JsonArray(root);
        }
        else
        {
            response["story"] = root;
        }

        if (!resolveRelations)
        {
            response["rel_uuids"] = new JsonArray(JsonValue.Create(uuid));
        }

        using var handler = CreateCollectionHandler(response.ToJsonString(), total: ["1"], perPage: ["25"]);
        using var http = CreateTransport(handler);
        var client = CreateClient(http);
        string[] fields = resolveRelations ? ["page.author"] : [];

        JsonObject content;
        if (collection)
        {
            var stories = await client.Stories<JsonObject>().ResolveRelations(fields).LoadAsync();
            content = Assert.Single(stories.Stories).Content;
        }
        else
        {
            var story = await client.Story<JsonObject>().WithSlug("home").ResolveRelations(fields).LoadAsync();
            Assert.NotNull(story);
            content = story.Content;
        }

        Assert.Single(handler.Requests);
        Assert.Equal(resolveRelations ? null : uuid, (string?)content["author"]);
    }

    [Fact]
    public async Task OverflowFetchPropagatesSecondaryHttpFailure()
    {
        const string primary = """
            {
              "story":{"content":{"component":"page","author":"00000000-0000-4000-8000-000000000021"}},
              "rel_uuids":["00000000-0000-4000-8000-000000000021"]
            }
            """;
        var requestCount = 0;
        using var handler = new StubHttpHandler(_ => Task.FromResult(++requestCount == 1
            ? CreateResponse(primary)
            : new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => client.Story<JsonObject>()
            .WithSlug("home").ResolveRelations("page.author").LoadAsync());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.StatusCode);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task OverflowFetchPropagatesCallerCancellationDuringSecondaryRequest()
    {
        const string primary = """
            {
              "story":{"content":{"component":"page","author":"00000000-0000-4000-8000-000000000021"}},
              "rel_uuids":["00000000-0000-4000-8000-000000000021"]
            }
            """;
        var requestCount = 0;
        var secondaryStarted = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingResponse = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new StubHttpHandler(token =>
        {
            if (++requestCount == 1)
            {
                return Task.FromResult(CreateResponse(primary));
            }

            secondaryStarted.SetResult(token);
            return pendingResponse.Task.WaitAsync(token);
        });
        using var http = CreateTransport(handler);
        using var callerCancellation = new CancellationTokenSource();
        var client = CreateClient(http);

        var load = client.Story<JsonObject>().WithSlug("home").ResolveRelations("page.author")
            .LoadAsync(callerCancellation.Token);
        var secondaryToken = await secondaryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        callerCancellation.Cancel();

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => load.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(callerCancellation.Token, exception.CancellationToken);
        Assert.True(secondaryToken.IsCancellationRequested);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData(false, LinkResolution.Url)]
    [InlineData(true, LinkResolution.Url)]
    [InlineData(false, LinkResolution.None)]
    [InlineData(true, LinkResolution.None)]
    public async Task RootLinkOverflowFetchesOnlyWhenLinkResolutionIsEnabled(bool collection, LinkResolution mode)
    {
        const string uuid = "00000000-0000-4000-8000-000000000021";
        var story = JsonNode.Parse($$$"""
            {
              "content":{"component":"teaser","cta":{
                "linktype":"story","id":"{{{uuid}}}","cached_url":"/old","resolved_url":"/unverified"
              }}
            }
            """)!;
        var primary = new JsonObject { ["link_uuids"] = new JsonArray(JsonValue.Create(uuid)) };
        if (collection)
        {
            primary["stories"] = new JsonArray(story);
        }
        else
        {
            primary["story"] = story;
        }

        var secondary = $$$"""
            {"stories":[{"uuid":"{{{uuid}}}","full_slug":"new/landing","content":{"component":"page"}}]}
            """;
        Queue<string> payloads = new([primary.ToJsonString(), secondary]);
        using var handler = new StubHttpHandler(_ =>
            Task.FromResult(CreateResponse(payloads.Dequeue(), total: ["1"], perPage: ["25"])));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        Multilink? link;
        if (collection)
        {
            var result = await client.Stories<TestTeaser>().ResolveLinks(mode).LoadAsync();
            link = Assert.Single(result.Stories).Content.Cta;
        }
        else
        {
            var result = await client.Story<TestTeaser>().WithSlug("home").ResolveLinks(mode).LoadAsync();
            Assert.NotNull(result);
            link = result.Content.Cta;
        }

        Assert.NotNull(link);
        Assert.Equal("/old", link.CachedUrl);
        Assert.Null(link.Anchor);
        if (mode == LinkResolution.None)
        {
            Assert.Single(handler.Requests);
            Assert.Null(link.ResolvedUrl);
            Assert.Null(link.Href);
        }
        else
        {
            Assert.Equal(2, handler.Requests.Count);
            var parameters = QueryParameters.Decode(handler.Requests[1].Uri.Query);
            Assert.Equal(uuid, parameters["by_uuids"]);
            Assert.Equal("new/landing", link.ResolvedUrl);
            Assert.Equal("new/landing", link.Href);
        }
    }

    [Fact]
    public async Task LinkOverflowBatchesMissingDestinationsAndKeepsUnavailableLinksUnresolved()
    {
        var uuids = Enumerable.Range(1, 51)
            .Select(index => Guid.Parse($"00000000-0000-4000-8000-{index:D12}"))
            .ToArray();
        var inlineUuid = Guid.Parse("00000000-0000-4000-8000-000000000052");
        var destinations = uuids.Append(inlineUuid).ToArray();
        var primary = JsonSerializer.Serialize(new
        {
            story = new
            {
                content = new
                {
                    component = "page",
                    navigation = destinations.Select(id =>
                        new { id, linktype = "story", cached_url = "/old", resolved_url = "/unverified" })
                }
            },
            links = new[] { new { uuid = inlineUuid, url = "/inline" } },
            link_uuids = destinations.Append(uuids[0]).Append(inlineUuid)
        });
        var firstBatch = JsonSerializer.Serialize(new
        {
            // The first requested destination is unavailable.
            stories = uuids[1..50].Select(uuid => new { uuid, path = $"/linked/{uuid}", content = new { component = "page" } })
        });
        var lastBatch = JsonSerializer.Serialize(new
        {
            stories = new[] { new { uuid = uuids[50], path = "/last-batch", content = new { component = "page" } } }
        });
        Queue<string> payloads = new([primary, firstBatch, lastBatch]);
        using var handler = new StubHttpHandler(_ => Task.FromResult(CreateResponse(payloads.Dequeue())));
        using var http = CreateTransport(handler);
        var client = CreateClient(http);

        var story = await client.Story<JsonObject>().WithSlug("home").ResolveLinks().LoadAsync();

        Assert.Equal(3, handler.Requests.Count);
        var firstParameters = QueryParameters.Decode(handler.Requests[1].Uri.Query);
        var lastParameters = QueryParameters.Decode(handler.Requests[2].Uri.Query);
        var firstRequested = firstParameters["by_uuids"].Split(',').Select(Guid.Parse).ToArray();
        var lastRequested = Guid.Parse(lastParameters["by_uuids"]);
        Assert.Equal(50, firstRequested.Length);
        Assert.Equal("50", firstParameters["per_page"]);
        Assert.Equal("1", lastParameters["per_page"]);
        Assert.Equal(uuids.Order(), firstRequested.Append(lastRequested).Order());

        Assert.NotNull(story);
        var links = Assert.IsType<JsonArray>(story.Content["navigation"]);
        Assert.Equal(destinations.Length, links.Count);
        var missingLink = Assert.IsType<JsonObject>(links[0]);
        Assert.False(missingLink.ContainsKey("resolved_url"));
        Assert.Equal("/old", (string?)missingLink["cached_url"]);
        Assert.Equal($"/linked/{uuids[1]}", (string?)links[1]!["resolved_url"]);
        Assert.Equal("/last-batch", (string?)links[50]!["resolved_url"]);
        Assert.Equal("/inline", (string?)links[51]!["resolved_url"]);
    }

    private static StubHttpHandler CreateCollectionHandler(string json, string[]? total, string[]? perPage) =>
        new(_ => Task.FromResult(CreateResponse(json, total, perPage)));

    private static HttpResponseMessage CreateResponse(string json, string[]? total = null, string[]? perPage = null)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) };
        if (total is not null)
        {
            response.Headers.Add("total", total);
        }

        if (perPage is not null)
        {
            response.Headers.Add("per_page", perPage);
        }

        return response;
    }

    private static HttpClient CreateTransport(StubHttpHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://delivery.example.test/v2/cdn/") };

    private static StoryblokClient CreateClient(HttpClient http)
    {
        var options = new StoryblokOptions { AccessToken = "fake-token" };
        TestComponentRegistration.RegisterPageComponents(options);
        return new StoryblokClient(http, Options.Create(options));
    }

    private static void AssertDestination(
        TestNavigationItem item, string label, string destination, string cached, string anchor, string href)
    {
        Assert.Equal(label, item.Label);
        Assert.NotNull(item.Link);
        Assert.Equal(destination, item.Link.ResolvedUrl);
        Assert.Equal(anchor, item.Link.Anchor);
        Assert.Equal(href, item.Link.Href);
        Assert.Equal(cached, item.Link.CachedUrl);
        Assert.Equal("", item.Link.Url);
    }
}
