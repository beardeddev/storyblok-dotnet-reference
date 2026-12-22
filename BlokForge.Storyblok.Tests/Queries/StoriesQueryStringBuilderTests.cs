using System.Globalization;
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

    [Fact]
    public void SerializesSortingInPriorityOrderWithNumericTypesAndNullPlacement()
    {
        var query = new StoriesQuery
        {
            SortBy =
            [
                new("slug"),
                new("name", SortDirection.Descending),
                new("content.rank", ValueType: SortValueType.Integer, NullPlacement: SortNullPlacement.Last),
                new("content.price", SortDirection.Descending, SortValueType.Float, SortNullPlacement.First)
            ]
        };

        var request = StoriesQueryStringBuilder.Build(query, "fake-token");

        var parameters = QueryParameters.Decode(request.Split('?', 2)[1]);
        Assert.Equal("slug:asc,name:desc,content.rank:asc:int:nulls_last,content.price:desc:float:nulls_first",
            parameters["sort_by"]);
    }

    [Theory]
    [InlineData(FilterOperator.Is, "is", "true")]
    [InlineData(FilterOperator.In, "in", "featured")]
    [InlineData(FilterOperator.NotIn, "not_in", "archived")]
    [InlineData(FilterOperator.Like, "like", "*news*")]
    [InlineData(FilterOperator.NotLike, "not_like", "*draft*")]
    [InlineData(FilterOperator.AnyInArray, "any_in_array", "featured")]
    [InlineData(FilterOperator.AllInArray, "all_in_array", "featured")]
    [InlineData(FilterOperator.GreaterThanDate, "gt_date", "2025-01-01 00:00")]
    [InlineData(FilterOperator.LessThanDate, "lt_date", "2026-01-01 00:00")]
    [InlineData(FilterOperator.GreaterThanInteger, "gt_int", "10")]
    [InlineData(FilterOperator.LessThanInteger, "lt_int", "20")]
    [InlineData(FilterOperator.GreaterThanFloat, "gt_float", "1.5")]
    [InlineData(FilterOperator.LessThanFloat, "lt_float", "2.75")]
    public void SerializesFilterOperator(FilterOperator filterOperator, string wireOperator, string value)
    {
        var query = new StoriesQuery { Filters = [new("value", filterOperator, [value])] };

        var request = StoriesQueryStringBuilder.Build(query, "fake-token");

        var parameters = QueryParameters.Decode(request.Split('?', 2)[1]);
        Assert.Equal(value, parameters[$"filter_query[value][{wireOperator}]"]);
    }

    [Fact]
    public void SerializesMultipleValuesAndEncodesSeparateAndFilterParameters()
    {
        var query = new StoriesQuery
        {
            Filters =
            [
                new("café&tag", FilterOperator.In, ["A+B", "tea & coffee=hot"]),
                new("price", FilterOperator.GreaterThanFloat, ["1.5"]),
                new("price", FilterOperator.LessThanFloat, ["9.75"])
            ]
        };

        var request = StoriesQueryStringBuilder.Build(query, "fake-token");

        Assert.Contains("filter_query%5Bcaf%C3%A9%26tag%5D%5Bin%5D=A%2BB%2Ctea%20%26%20coffee%3Dhot", request);
        var parameters = QueryParameters.Decode(request.Split('?', 2)[1]);
        Assert.Equal("A+B,tea & coffee=hot", parameters["filter_query[café&tag][in]"]);
        Assert.Equal("1.5", parameters["filter_query[price][gt_float]"]);
        Assert.Equal("9.75", parameters["filter_query[price][lt_float]"]);
        Assert.Equal(7, parameters.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SerializesRepeatedOrFiltersAndKeepsAndFiltersOutsideTheGroup(bool includeAndFilter)
    {
        var query = new StoriesQuery
        {
            Filters = includeAndFilter ? [new("featured", FilterOperator.Is, ["true"])] : [],
            AnyFilters =
            [
                new("headline", FilterOperator.Like, ["*café & tea*"]),
                new("headline", FilterOperator.Like, ["*A+B*"]),
                new("category", FilterOperator.In, ["news", "features"])
            ]
        };

        var request = StoriesQueryStringBuilder.Build(query, "fake-token");

        // Keep duplicate wire keys so both occurrences of the headline filter can be verified.
        var filters = request.Split('?', 2)[1].Split('&')
            .Where(parameter => parameter.StartsWith("filter_query", StringComparison.Ordinal))
            .ToArray();
        string[] expectedOrFilters =
        [
            "filter_query%5B__or%5D%5B%5D%5Bheadline%5D%5Blike%5D=%2Acaf%C3%A9%20%26%20tea%2A",
            "filter_query%5B__or%5D%5B%5D%5Bheadline%5D%5Blike%5D=%2AA%2BB%2A",
            "filter_query%5B__or%5D%5B%5D%5Bcategory%5D%5Bin%5D=news%2Cfeatures"
        ];

        Assert.Equal(expectedOrFilters, filters.Where(parameter =>
            parameter.StartsWith("filter_query%5B__or%5D", StringComparison.Ordinal)));
        Assert.Equal(includeAndFilter ? 4 : 3, filters.Length);
        if (includeAndFilter)
        {
            Assert.Contains("filter_query%5Bfeatured%5D%5Bis%5D=true", filters);
        }
    }

    [Fact]
    public void SerializesBatchIdsAsInvariantCommaSeparatedDecimalValues()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var query = new StoriesQuery { Ids = [3_000_000_000, 1, long.MaxValue] };

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
            var request = StoriesQueryStringBuilder.Build(query, "fake-token");

            var parameters = QueryParameters.Decode(request.Split('?', 2)[1]);
            Assert.Equal("3000000000,1,9223372036854775807", parameters["by_ids"]);
            Assert.DoesNotContain("by_uuids", parameters.Keys);
            Assert.DoesNotContain("by_uuids_ordered", parameters.Keys);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData(false, "by_uuids", "by_uuids_ordered")]
    [InlineData(true, "by_uuids_ordered", "by_uuids")]
    public void SerializesBatchUuidsInCanonicalFormatAndInputOrder(
        bool preserveOrder, string expectedParameter, string excludedParameter)
    {
        var query = new StoriesQuery
        {
            Uuids =
            [
                Guid.Parse("{ABCDEF00-1234-4ABC-8DEF-123456789ABC}"),
                Guid.Parse("0000000012344abc8def123456789abc")
            ],
            PreserveUuidOrder = preserveOrder
        };

        var request = StoriesQueryStringBuilder.Build(query, "fake-token");

        var parameters = QueryParameters.Decode(request.Split('?', 2)[1]);
        Assert.Equal("abcdef00-1234-4abc-8def-123456789abc,00000000-1234-4abc-8def-123456789abc",
            parameters[expectedParameter]);
        Assert.DoesNotContain(excludedParameter, parameters.Keys);
        Assert.DoesNotContain("by_ids", parameters.Keys);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "1")]
    public void AssetResolutionFlagIsSerializedOnlyWhenEnabledForBothEndpoints(bool enabled, string? expected)
    {
        var single = new StoryQuery { Identifier = "home", ResolveAssets = enabled };
        var collection = new StoriesQuery { ResolveAssets = enabled };

        var singleRequest = StoryQueryStringBuilder.Build(single, "fake-token");
        var collectionRequest = StoriesQueryStringBuilder.Build(collection, "fake-token");

        Assert.Equal(expected, QueryParameters.Decode(singleRequest.Split('?', 2)[1]).GetValueOrDefault("resolve_assets"));
        Assert.Equal(expected, QueryParameters.Decode(collectionRequest.Split('?', 2)[1]).GetValueOrDefault("resolve_assets"));
    }
}
