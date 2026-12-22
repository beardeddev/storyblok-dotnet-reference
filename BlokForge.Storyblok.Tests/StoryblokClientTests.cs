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

    private static StubHttpHandler CreateCollectionHandler(string json, string[]? total, string[]? perPage) =>
        new(_ =>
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

            return Task.FromResult(response);
        });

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
