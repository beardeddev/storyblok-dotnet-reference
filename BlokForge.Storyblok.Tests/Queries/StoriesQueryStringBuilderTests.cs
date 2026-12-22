using BlokForge.Storyblok.Queries;
using BlokForge.Storyblok.Tests.Infrastructure;

namespace BlokForge.Storyblok.Tests.Queries;

public sealed class StoriesQueryStringBuilderTests
{
    [Fact]
    public void BuildsCollectionEndpointWithDefaultPaginationAndOmitsUnsetFilters()
    {
        var query = new StoriesQuery { Language = " " };

        var request = StoriesQueryStringBuilder.Build(query, "fake-token");

        var parts = request.Split('?', 2);
        Assert.Equal("stories", parts[0]);
        var parameters = QueryParameters.Decode(parts[1]);
        Assert.Equal(4, parameters.Count);
        Assert.Equal("fake-token", parameters["token"]);
        Assert.Equal("published", parameters["version"]);
        Assert.Equal("1", parameters["page"]);
        Assert.Equal("25", parameters["per_page"]);
    }

    [Fact]
    public void SerializesFiltersAndEncodesSlugPrefixAsAQueryValue()
    {
        var query = new StoriesQuery
        {
            Version = StoryVersion.Draft,
            ContentType = "page",
            StartsWith = "articles/café & tea/",
            Language = "es-co",
            FallbackLanguage = "es_co",
            CacheVersion = 3_000_000_000,
            Page = 3,
            PageSize = 100
        };

        var request = StoriesQueryStringBuilder.Build(query, "fake +&");

        Assert.Contains("starts_with=articles%2Fcaf%C3%A9%20%26%20tea%2F", request);
        var parameters = QueryParameters.Decode(request.Split('?', 2)[1]);
        Assert.Equal("fake +&", parameters["token"]);
        Assert.Equal("draft", parameters["version"]);
        Assert.Equal("page", parameters["content_type"]);
        Assert.Equal("articles/café & tea/", parameters["starts_with"]);
        Assert.Equal("es-co", parameters["language"]);
        Assert.Equal("es_co", parameters["fallback_lang"]);
        Assert.Equal("3000000000", parameters["cv"]);
        Assert.Equal("3", parameters["page"]);
        Assert.Equal("100", parameters["per_page"]);
    }

    [Theory]
    [InlineData(LinkResolution.Url, "url", 1)]
    [InlineData(LinkResolution.Link, "link", 2)]
    [InlineData(LinkResolution.Story, "story", null)]
    public void SerializesResolutionParameters(LinkResolution mode, string wireMode, int? linkLevel)
    {
        var query = new StoriesQuery
        {
            ResolveLinks = mode,
            ResolveLinksLevel = linkLevel,
            ResolveLinksInRelations = true,
            ResolveRelations = ["page.author", "page.topics"],
            ResolveLevel = 2
        };

        var request = StoriesQueryStringBuilder.Build(query, "fake-token");

        var parameters = QueryParameters.Decode(request.Split('?', 2)[1]);
        Assert.Equal(wireMode, parameters["resolve_links"]);
        Assert.Equal(linkLevel?.ToString(), parameters.GetValueOrDefault("resolve_links_level"));
        Assert.Equal("1", parameters["resolve_links_in_relations"]);
        Assert.Equal("page.author,page.topics", parameters["resolve_relations"]);
        Assert.Equal("2", parameters["resolve_level"]);
    }
}
