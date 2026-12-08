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
        string[] fields = ["original"];
        var builder = new RecordingClient().Story<TestContent>().WithSlug("home")
            .ResolveRelations(fields).IncludeFields(fields).ExcludeFields(fields).ExcludeStoryFields(fields);

        fields[0] = "mutated";
        var query = builder.Build();

        Assert.Equal(["original"], query.ResolveRelations);
        Assert.Equal(["original"], query.IncludingFields);
        Assert.Equal(["original"], query.ExcludingFields);
        Assert.Equal(["original"], query.ExcludingStoryFields);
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

        Assert.Throws<InvalidOperationException>(() => builder.Build());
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

        Assert.Throws<InvalidOperationException>(() => builder.Build());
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

        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Fact]
    public void BuildCurrentlyAcceptsEmptyUuidAndUndefinedVersionAndLinkMode()
    {
        var builder = new RecordingClient().Story<TestContent>().WithUuid(Guid.Empty)
            .WithVersion((StoryVersion)99).ResolveLinks((LinkResolution)99);

        var query = builder.Build();

        Assert.Equal(Guid.Empty.ToString(), query.Identifier);
        Assert.Equal(StoryFindBy.Uuid, query.FindBy);
        Assert.Equal((StoryVersion)99, query.Version);
        Assert.Equal((LinkResolution)99, query.ResolveLinks);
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
