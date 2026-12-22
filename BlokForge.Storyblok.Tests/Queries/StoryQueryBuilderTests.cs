using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Queries;

namespace BlokForge.Storyblok.Tests.Queries;

public sealed class StoryQueryBuilderTests
{
    [Fact]
    public void SwitchingLookupModesPreservesPreviouslyBuiltQueries()
    {
        var builder = new RecordingClient().Story<TestContent>();
        var uuid = Guid.Parse("00000000-0000-4000-8000-000000000001");

        var bySlug = builder.WithSlug("news/home").Build();
        var byId = builder.WithId(3_000_000_000).Build();
        var byUuid = builder.WithUuid(uuid).Build();
        var backToSlug = builder.WithSlug("home").Build();

        Assert.Equal(("news/home", StoryFindBy.Slug), (bySlug.Identifier, bySlug.FindBy));
        Assert.Equal(("3000000000", StoryFindBy.Id), (byId.Identifier, byId.FindBy));
        Assert.Equal((uuid.ToString(), StoryFindBy.Uuid), (byUuid.Identifier, byUuid.FindBy));
        Assert.Equal(("home", StoryFindBy.Slug), (backToSlug.Identifier, backToSlug.FindBy));
    }

    [Theory]
    [InlineData(StoryVersion.Published, LinkResolution.None, 1)]
    [InlineData(StoryVersion.Draft, LinkResolution.Url, 2)]
    [InlineData(StoryVersion.Draft, LinkResolution.Link, 1)]
    [InlineData(StoryVersion.Published, LinkResolution.Story, 2)]
    public void FluentMethodsSetQueryOptions(StoryVersion version, LinkResolution links, int depth)
    {
        var builder = new RecordingClient().Story<TestContent>();
        const string mapping = "00000000-0000-4000-8000-000000000001:00000000-0000-4000-8000-000000000002";

        var query = builder.WithSlug("home")
            .WithVersion(version)
            .WithLanguage("uk")
            .WithFallbackLanguage("es_co")
            .ResolveLinks(links)
            .WithResolveLinksLevel(depth)
            .ResolveRelations("page.author", "page.topics")
            .ResolveLinksInRelations(links != LinkResolution.None)
            .WithResolveLevel(2)
            .ResolveAssets()
            .FromRelease("123")
            .WithContentType("page")
            .WithCacheVersion(1717516800)
            .IncludeFields("title", "body")
            .ExcludeFields("image")
            .ExcludeStoryFields("alternates")
            .ResolveExperimentVariants(mapping)
            .WithTaxonomyTerms()
            .Build();

        Assert.Equal(version, query.Version);
        Assert.Equal("uk", query.Language);
        Assert.Equal("es_co", query.FallbackLanguage);
        Assert.Equal(links, query.ResolveLinks);
        Assert.Equal(depth, query.ResolveLinksLevel);
        Assert.Equal(["page.author", "page.topics"], query.ResolveRelations);
        Assert.Equal(links != LinkResolution.None, query.ResolveLinksInRelations);
        Assert.Equal(2, query.ResolveLevel);
        Assert.True(query.ResolveAssets);
        Assert.Equal("123", query.FromRelease);
        Assert.Equal("page", query.ContentType);
        Assert.Equal(1717516800, query.CacheVersion);
        Assert.Equal(["title", "body"], query.IncludingFields);
        Assert.Equal(["image"], query.ExcludingFields);
        Assert.Equal(["alternates"], query.ExcludingStoryFields);
        Assert.Equal(mapping, query.ResolveExperimentVariants);
        Assert.True(query.WithTaxonomyTerms);
    }

    [Fact]
    public void FieldCollectionsAreCopiedWhenPassedToBuilder()
    {
        string[] fields = ["page.original"];
        var builder = new RecordingClient().Story<TestContent>().WithSlug("home")
            .ResolveRelations(fields).IncludeFields(fields).ExcludeFields(fields).ExcludeStoryFields(fields);

        fields[0] = "page.mutated";
        var query = builder.Build();

        Assert.Equal(["page.original"], query.ResolveRelations);
        Assert.Equal(["page.original"], query.IncludingFields);
        Assert.Equal(["page.original"], query.ExcludingFields);
        Assert.Equal(["page.original"], query.ExcludingStoryFields);
    }

    [Fact]
    public async Task LoadAsyncPassesQueryAndCancellationTokenToClient()
    {
        var client = new RecordingClient();
        var builder = client.Story<TestContent>().WithSlug("home").ResolveLinks();
        using var cancellation = new CancellationTokenSource();

        var story = await builder.LoadAsync(cancellation.Token);

        Assert.Same(client.Result, story);
        Assert.Equal(new StoryQuery { Identifier = "home", ResolveLinks = LinkResolution.Url }, client.Query);
        Assert.Equal(cancellation.Token, client.Token);
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public void BuildRequiresAnIdentifier()
    {
        var builder = new RecordingClient().Story<TestContent>();

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t")]
    public void WithSlugRejectsBlankIdentifiers(string slug)
    {
        var builder = new RecordingClient().Story<TestContent>();

        Assert.Throws<ArgumentException>(() => builder.WithSlug(slug));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void WithIdRejectsNonPositiveIds(long id)
    {
        var builder = new RecordingClient().Story<TestContent>();

        Assert.Throws<ArgumentOutOfRangeException>(() => builder.WithId(id));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(3)]
    public void BuildRejectsUnsupportedLinkResolutionDepth(int depth)
    {
        var builder = new RecordingClient().Story<TestContent>().WithSlug("home").WithResolveLinksLevel(depth);

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ResolvingLinksInRelationsRequiresBothKindsOfResolution(bool links, bool relations)
    {
        var builder = new RecordingClient().Story<TestContent>().WithSlug("home")
            .ResolveLinks(links ? LinkResolution.Url : LinkResolution.None)
            .ResolveRelations(relations ? ["page.author"] : [])
            .ResolveLinksInRelations();

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    [Fact]
    public void BuildRejectsEmptyUuid()
    {
        var builder = new RecordingClient().Story<TestContent>().WithUuid(Guid.Empty);

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    [Fact]
    public void BuildRejectsUndefinedStoryVersion()
    {
        var builder = new RecordingClient().Story<TestContent>().WithSlug("home").WithVersion((StoryVersion)99);

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    [Fact]
    public void BuildRejectsUndefinedLinkResolutionMode()
    {
        var builder = new RecordingClient().Story<TestContent>().WithSlug("home").ResolveLinks((LinkResolution)99);

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    [Fact]
    public void DependentResolutionOptionsCanBeConfiguredInEitherOrder()
    {
        var client = new RecordingClient();

        var prerequisitesFirst = client.Story<TestContent>().WithSlug("home")
            .ResolveLinks().ResolveRelations("page.author").ResolveLinksInRelations().Build();
        var prerequisitesLast = client.Story<TestContent>()
            .ResolveLinksInRelations().ResolveRelations("page.author").ResolveLinks().WithSlug("home").Build();

        Assert.Equal(prerequisitesFirst.Identifier, prerequisitesLast.Identifier);
        Assert.Equal(LinkResolution.Url, prerequisitesFirst.ResolveLinks);
        Assert.Equal(prerequisitesFirst.ResolveLinks, prerequisitesLast.ResolveLinks);
        Assert.Equal(["page.author"], prerequisitesFirst.ResolveRelations);
        Assert.Equal(prerequisitesFirst.ResolveRelations, prerequisitesLast.ResolveRelations);
        Assert.True(prerequisitesFirst.ResolveLinksInRelations);
        Assert.True(prerequisitesLast.ResolveLinksInRelations);
    }

    [Fact]
    public void LoadAsyncRejectsInvalidQueryBeforeCallingClient()
    {
        var client = new RecordingClient();
        var builder = client.Story<TestContent>().WithSlug("home").ResolveRelations("author");

        Assert.Throws<ArgumentException>(() => { _ = builder.LoadAsync(); });
        Assert.Equal(0, client.Calls);
    }

    [Fact]
    public void CollectionBuilderSetsFiltersAndPreservesPreviouslyBuiltQueries()
    {
        var builder = new RecordingClient().Stories<TestContent>();
        var defaults = builder.Build();

        var query = builder.WithVersion(StoryVersion.Draft)
            .WithContentType("page")
            .StartsWith("articles/")
            .WithLanguage("es-co")
            .WithFallbackLanguage("es_co")
            .WithCacheVersion(3_000_000_000)
            .WithPage(2).WithPageSize(100)
            .Build();

        Assert.Equal(new StoriesQuery
        {
            Version = StoryVersion.Draft,
            ContentType = "page",
            StartsWith = "articles/",
            Language = "es-co",
            FallbackLanguage = "es_co",
            CacheVersion = 3_000_000_000,
            Page = 2,
            PageSize = 100
        }, query);
        Assert.Equal(StoryVersion.Published, defaults.Version);
        Assert.Equal(1, defaults.Page);
        Assert.Equal(25, defaults.PageSize);
        Assert.Null(defaults.StartsWith);
    }

    [Fact]
    public void CollectionBuilderSetsResolutionOptions()
    {
        var builder = new RecordingClient().Stories<TestContent>();

        var query = builder.ResolveLinksInRelations()
            .ResolveRelations("page.author", "page.topics")
            .ResolveLinks(LinkResolution.Link)
            .WithResolveLinksLevel(1)
            .WithResolveLevel(2)
            .Build();

        Assert.Equal(LinkResolution.Link, query.ResolveLinks);
        Assert.Equal(1, query.ResolveLinksLevel);
        Assert.True(query.ResolveLinksInRelations);
        Assert.Equal(["page.author", "page.topics"], query.ResolveRelations);
        Assert.Equal(2, query.ResolveLevel);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void CollectionBuilderAcceptsPageSizeBoundaries(int pageSize)
    {
        var builder = new RecordingClient().Stories<TestContent>().WithPageSize(pageSize);

        var query = builder.Build();

        Assert.Equal(pageSize, query.PageSize);
    }

    [Theory]
    [InlineData(-1, 25, nameof(StoriesQuery.Page))]
    [InlineData(0, 25, nameof(StoriesQuery.Page))]
    [InlineData(1, 0, nameof(StoriesQuery.PageSize))]
    [InlineData(1, 101, nameof(StoriesQuery.PageSize))]
    public void CollectionBuilderRejectsInvalidPagination(int page, int pageSize, string property)
    {
        var builder = new RecordingClient().Stories<TestContent>().WithPage(page).WithPageSize(pageSize);

        Assert.Throws<ArgumentOutOfRangeException>(property, () => builder.Build());
    }

    [Fact]
    public async Task CollectionLoadAsyncDelegatesToCollectionClient()
    {
        var client = new RecordingClient();
        var builder = client.Stories<TestContent>().WithPage(4).WithPageSize(5);

        var collection = await builder.LoadAsync();

        Assert.Same(client.CollectionResult, collection);
        Assert.Equal(new StoriesQuery { Page = 4, PageSize = 5 }, client.QueryCollection);
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public void CollectionBuilderPreservesSortingAndFilteringSnapshots()
    {
        string[] categories = ["news", "features"];
        var builder = new RecordingClient().Stories<TestContent>()
            .SortBy("slug")
            .Where("category", FilterOperator.In, categories);
        var first = builder.Build();

        categories[0] = "changed";
        var second = builder.SortBy("created_at", SortDirection.Descending)
            .Where("featured", FilterOperator.Is, "true")
            .Build();

        Assert.Equal(new StorySort("slug", SortDirection.Ascending), Assert.Single(first.SortBy));
        var initialFilter = Assert.Single(first.Filters);
        Assert.Equal("category", initialFilter.Field);
        Assert.Equal(FilterOperator.In, initialFilter.Operator);
        Assert.Equal(["news", "features"], initialFilter.Values);
        Assert.Equal([first.SortBy[0], new StorySort("created_at", SortDirection.Descending)], second.SortBy);
        Assert.Collection(second.Filters,
            filter =>
            {
                Assert.Equal("category", filter.Field);
                Assert.Equal(["news", "features"], filter.Values);
            },
            filter =>
            {
                Assert.Equal("featured", filter.Field);
                Assert.Equal(FilterOperator.Is, filter.Operator);
                Assert.Equal("true", Assert.Single(filter.Values));
            });
    }

    [Fact]
    public void WhereAnyAppendsToOneGroupAndCopiesCallerOwnedFiltersAndValues()
    {
        string[] categories = ["news", "features"];
        StoryFilter[] filters = [new("category", FilterOperator.In, categories)];
        var builder = new RecordingClient().Stories<TestContent>().WhereAny(filters);
        var first = builder.Build();

        categories[0] = "changed";
        filters[0] = new StoryFilter("featured", FilterOperator.Is, ["false"]);
        var second = builder.WhereAny(
                new StoryFilter("category", FilterOperator.In, ["events"]),
                new StoryFilter("featured", FilterOperator.Is, ["true"]))
            .Build();

        var original = Assert.Single(first.AnyFilters);
        Assert.Equal("category", original.Field);
        Assert.Equal(FilterOperator.In, original.Operator);
        Assert.Equal(["news", "features"], original.Values);
        Assert.Collection(second.AnyFilters,
            filter => Assert.Equal(original, filter),
            filter =>
            {
                Assert.Equal("category", filter.Field);
                Assert.Equal(FilterOperator.In, filter.Operator);
                Assert.Equal("events", Assert.Single(filter.Values));
            },
            filter =>
            {
                Assert.Equal("featured", filter.Field);
                Assert.Equal(FilterOperator.Is, filter.Operator);
                Assert.Equal("true", Assert.Single(filter.Values));
            });
        Assert.Empty(first.Filters);
        Assert.Empty(second.Filters);
    }

    [Fact]
    public void BatchLookupSwitchesModesAndPreservesSnapshotsAndCallerArrays()
    {
        long[] ids = [3_000_000_000, 42];
        var firstUuid = Guid.Parse("a0000000-0000-4000-8000-000000000002");
        var secondUuid = Guid.Parse("a0000000-0000-4000-8000-000000000001");
        Guid[] uuids = [firstUuid, secondUuid];
        var builder = new RecordingClient().Stories<TestContent>().ByIds(ids);

        ids[0] = 99;
        var byId = builder.Build();
        builder.ByUuidsOrdered(uuids);
        uuids[0] = Guid.Empty;
        var ordered = builder.Build();
        var unordered = builder.ByUuids(secondUuid, firstUuid).Build();
        var backToIds = builder.ByUuidsOrdered(firstUuid).ByIds(7).Build();

        Assert.Equal([3_000_000_000L, 42L], byId.Ids);
        Assert.Empty(byId.Uuids);
        Assert.False(byId.PreserveUuidOrder);
        Assert.Empty(ordered.Ids);
        Assert.Equal([firstUuid, secondUuid], ordered.Uuids);
        Assert.True(ordered.PreserveUuidOrder);
        Assert.Empty(unordered.Ids);
        Assert.Equal([secondUuid, firstUuid], unordered.Uuids);
        Assert.False(unordered.PreserveUuidOrder);
        Assert.Equal([7L], backToIds.Ids);
        Assert.Empty(backToIds.Uuids);
        Assert.False(backToIds.PreserveUuidOrder);
    }

    [Fact]
    public void BatchBuilderRejectsEmptyIdentifierArrays()
    {
        var builder = new RecordingClient().Stories<TestContent>();

        Assert.Throws<ArgumentException>("ids", () => builder.ByIds());
        Assert.Throws<ArgumentException>("uuids", () => builder.ByUuids());
        Assert.Throws<ArgumentException>("uuids", () => builder.ByUuidsOrdered());
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void BatchBuilderRejectsNonPositiveIds(long invalidId)
    {
        var builder = new RecordingClient().Stories<TestContent>().ByIds(1, invalidId);

        Assert.Throws<ArgumentException>("query", () => builder.Build());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BatchBuilderRejectsEmptyUuidForEitherUuidMode(bool ordered)
    {
        var builder = new RecordingClient().Stories<TestContent>();
        var query = ordered ? builder.ByUuidsOrdered(Guid.Empty) : builder.ByUuids(Guid.Empty);

        Assert.Throws<ArgumentException>("query", () => query.Build());
    }

    [Fact]
    public void AssetResolutionIsOptInForBothBuilders()
    {
        var client = new RecordingClient();
        var single = client.Story<TestContent>().WithSlug("home");
        var collection = client.Stories<TestContent>();
        var defaultStory = single.Build();
        var defaultCollection = collection.Build();

        var enabledStory = single.ResolveAssets().Build();
        var enabledCollection = collection.ResolveAssets().Build();
        var disabledStory = single.ResolveAssets(false).Build();
        var disabledCollection = collection.ResolveAssets(false).Build();

        Assert.False(defaultStory.ResolveAssets);
        Assert.False(defaultCollection.ResolveAssets);
        Assert.True(enabledStory.ResolveAssets);
        Assert.True(enabledCollection.ResolveAssets);
        Assert.False(disabledStory.ResolveAssets);
        Assert.False(disabledCollection.ResolveAssets);
    }

    private sealed class TestContent
    {
    }

    private sealed class RecordingClient : IStoryblokClient
    {
        public Story<TestContent> Result { get; } = new() { Content = new TestContent() };
        public StoryCollection<TestContent> CollectionResult { get; } = new()
        {
            Stories = [],
            Total = 0,
            Page = 4,
            PageSize = 5
        };
        public StoryQuery? Query { get; private set; }
        public StoriesQuery? QueryCollection { get; private set; }
        public CancellationToken Token { get; private set; }
        public int Calls { get; private set; }

        public Task<Story<T>?> GetStoryAsync<T>(StoryQuery query, CancellationToken cancellationToken)
        {
            Query = query;
            Token = cancellationToken;
            Calls++;
            return Task.FromResult((Story<T>?)(object)Result);
        }

        public Task<StoryCollection<T>> GetStoriesAsync<T>(StoriesQuery queryCollection, CancellationToken cancellationToken = default)
        {
            QueryCollection = queryCollection;
            Token = cancellationToken;
            Calls++;
            return Task.FromResult((StoryCollection<T>)(object)CollectionResult);
        }
    }
}
