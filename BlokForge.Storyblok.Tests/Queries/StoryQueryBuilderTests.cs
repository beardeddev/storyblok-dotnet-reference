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

    private sealed class TestContent
    {
    }

    private sealed class RecordingClient : IStoryblokClient
    {
        public Story<TestContent> Result { get; } = new() { Content = new TestContent() };
        public StoryQuery? Query { get; private set; }
        public CancellationToken Token { get; private set; }
        public int Calls { get; private set; }

        public Task<Story<T>?> GetStoryAsync<T>(StoryQuery query, CancellationToken cancellationToken)
        {
            Query = query;
            Token = cancellationToken;
            Calls++;
            return Task.FromResult((Story<T>?)(object)Result);
        }
    }
}
