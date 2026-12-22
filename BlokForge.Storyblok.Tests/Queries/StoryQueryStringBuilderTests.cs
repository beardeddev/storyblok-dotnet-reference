using System.Globalization;
using BlokForge.Storyblok.Queries;
using BlokForge.Storyblok.Tests.Infrastructure;

namespace BlokForge.Storyblok.Tests.Queries;

public sealed class StoryQueryStringBuilderTests
{
    [Theory]
    [InlineData(StoryFindBy.Slug, "news/home", null)]
    [InlineData(StoryFindBy.Id, "3000000000", null)]
    [InlineData(StoryFindBy.Uuid, "00000000-0000-4000-8000-000000000001", "uuid")]
    public void OnlyUuidLookupAddsFindBy(StoryFindBy mode, string identifier, string? findBy)
    {
        var query = new StoryQuery { Identifier = identifier, FindBy = mode };

        var request = StoryQueryStringBuilder.Build(query, "fake-token");

        Assert.Equal($"stories/{identifier}", request.Split('?')[0]);
        Assert.Equal(findBy, ReadParameters(request).GetValueOrDefault("find_by"));
    }

    [Theory]
    [InlineData(StoryVersion.Published, "published", LinkResolution.None, null)]
    [InlineData(StoryVersion.Draft, "draft", LinkResolution.Url, "url")]
    [InlineData(StoryVersion.Published, "published", LinkResolution.Link, "link")]
    [InlineData(StoryVersion.Draft, "draft", LinkResolution.Story, "story")]
    public void SerializesVersionAndLinkMode(
        StoryVersion version, string expectedVersion, LinkResolution links, string? expectedLinks)
    {
        var query = new StoryQuery { Identifier = "home", Version = version, ResolveLinks = links };

        var parameters = ReadParameters(StoryQueryStringBuilder.Build(query, "fake-token"));

        Assert.Equal(expectedVersion, parameters["version"]);
        Assert.Equal(expectedLinks, parameters.GetValueOrDefault("resolve_links"));
    }

    [Fact]
    public void OptionalParametersUseDocumentedNamesAndValues()
    {
        const string variants = "00000000-0000-4000-8000-000000000001:00000000-0000-4000-8000-000000000002";
        var query = new StoryQuery
        {
            Identifier = "home",
            ResolveLinks = LinkResolution.Url,
            ResolveLinksLevel = 2,
            ResolveLinksInRelations = true,
            ResolveRelations = ["page.author", "page.topics"],
            ResolveLevel = 2,
            ResolveAssets = true,
            FromRelease = "42",
            ContentType = "page",
            Language = "es-co",
            FallbackLanguage = "es_co",
            IncludingFields = ["title", "body"],
            ExcludingFields = ["image", "summary"],
            ExcludingStoryFields = ["alternates", "translated_slugs"],
            ResolveExperimentVariants = variants,
            WithTaxonomyTerms = true
        };

        var parameters = ReadParameters(StoryQueryStringBuilder.Build(query, "fake-token"));

        Assert.Equal("2", parameters["resolve_links_level"]);
        Assert.Equal("1", parameters["resolve_links_in_relations"]);
        Assert.Equal("page.author,page.topics", parameters["resolve_relations"]);
        Assert.Equal("2", parameters["resolve_level"]);
        Assert.Equal("1", parameters["resolve_assets"]);
        Assert.Equal("42", parameters["from_release"]);
        Assert.Equal("page", parameters["content_type"]);
        Assert.Equal("es-co", parameters["language"]);
        Assert.Equal("es_co", parameters["fallback_lang"]);
        Assert.Equal("title,body", parameters["including_fields"]);
        Assert.Equal("image,summary", parameters["excluding_fields"]);
        Assert.Equal("alternates,translated_slugs", parameters["excluding_story_fields"]);
        Assert.Equal(variants, parameters["resolve_experiment_variants"]);
        Assert.Equal("1", parameters["with_taxonomy_terms"]);
    }

    [Fact]
    public void OmitsNullBlankEmptyAndDisabledParameters()
    {
        var query = new StoryQuery { Identifier = "home", Language = " " };

        var parameters = ReadParameters(StoryQueryStringBuilder.Build(query, "fake-token"));

        Assert.Equal(2, parameters.Count);
        Assert.Equal("fake-token", parameters["token"]);
        Assert.Equal("published", parameters["version"]);
    }

    [Fact]
    public void EscapesIndividualPathSegmentsAndQueryValues()
    {
        var query = new StoryQuery { Identifier = "news/café & tea?#/", Language = "a+b&c=d" };

        var request = StoryQueryStringBuilder.Build(query, "fake +&=/");

        Assert.Equal("stories/news/caf%C3%A9%20%26%20tea%3F%23/", request.Split('?')[0]);
        Assert.Contains("token=fake%20%2B%26%3D%2F", request);
        Assert.Contains("language=a%2Bb%26c%3Dd", request);
        Assert.Equal("fake +&=/", ReadParameters(request)["token"]);
        Assert.Equal("a+b&c=d", ReadParameters(request)["language"]);
    }

    [Fact]
    public void CacheVersionUsesInvariantCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NegativeSign = "~";
        var query = new StoryQuery { Identifier = "home", CacheVersion = -3_000_000_000 };

        try
        {
            CultureInfo.CurrentCulture = culture;
            var parameters = ReadParameters(StoryQueryStringBuilder.Build(query, "fake-token"));

            Assert.Equal("-3000000000", parameters["cv"]);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void RejectsNullQuery()
    {
        Assert.Throws<ArgumentNullException>(() => StoryQueryStringBuilder.Build(null!, "fake-token"));
    }

    [Theory]
    [InlineData("", "token")]
    [InlineData("home", " ")]
    public void RejectsBlankIdentifierOrToken(string identifier, string token)
    {
        var query = new StoryQuery { Identifier = identifier };

        Assert.Throws<ArgumentException>(() => StoryQueryStringBuilder.Build(query, token));
    }

    [Theory]
    [InlineData((StoryVersion)99, LinkResolution.None)]
    [InlineData(StoryVersion.Published, (LinkResolution)99)]
    public void RejectsUndefinedVersionAndLinkMode(StoryVersion version, LinkResolution links)
    {
        var query = new StoryQuery { Identifier = "home", Version = version, ResolveLinks = links };

        Assert.Throws<ArgumentException>(() => StoryQueryStringBuilder.Build(query, "fake-token"));
    }

    [Fact]
    public void RejectsUndefinedLookupMode()
    {
        var query = new StoryQuery { Identifier = "home", FindBy = (StoryFindBy)99 };

        Assert.Throws<ArgumentException>(() => StoryQueryStringBuilder.Build(query, "fake-token"));
    }

    [Theory]
    [InlineData(StoryFindBy.Slug, "news/../home")]
    [InlineData(StoryFindBy.Id, "9223372036854775808")]
    [InlineData(StoryFindBy.Uuid, "00000000-0000-0000-0000-000000000000")]
    public void RejectsInvalidIdentifiersInDirectlyConstructedQueries(StoryFindBy mode, string identifier)
    {
        var query = new StoryQuery { Identifier = identifier, FindBy = mode };

        Assert.Throws<ArgumentException>(() => StoryQueryStringBuilder.Build(query, "fake-token"));
    }

    [Fact]
    public void RejectsInvalidRelationResolutionLevelInDirectlyConstructedQuery()
    {
        var query = new StoryQuery { Identifier = "home", ResolveRelations = ["page.author"], ResolveLevel = 1 };

        Assert.Throws<ArgumentException>(() => StoryQueryStringBuilder.Build(query, "fake-token"));
    }

    private static Dictionary<string, string> ReadParameters(string request) =>
        QueryParameters.Decode(request.Split('?', 2)[1]);
}
