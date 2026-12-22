using BlokForge.Storyblok.Queries;

namespace BlokForge.Storyblok.Tests.Queries;

public sealed class StoriesQueryValidatorTests
{
    [Theory]
    [InlineData((LinkResolution)99, null, null, false, true)]
    [InlineData(LinkResolution.Url, 0, null, false, true)]
    [InlineData(LinkResolution.Url, 3, null, false, true)]
    [InlineData(LinkResolution.Url, null, 1, false, true)]
    [InlineData(LinkResolution.None, null, null, true, true)]
    [InlineData(LinkResolution.Url, null, null, true, false)]
    public void RejectsSameInvalidResolutionOptionsAsSingleStoryQuery(
        LinkResolution links, int? linkLevel, int? relationLevel, bool linksInRelations, bool hasRelations)
    {
        IReadOnlyList<string> relations = hasRelations ? ["page.author"] : [];
        var collection = new StoriesQuery
        {
            ResolveLinks = links,
            ResolveLinksLevel = linkLevel,
            ResolveLevel = relationLevel,
            ResolveLinksInRelations = linksInRelations,
            ResolveRelations = relations
        };
        var single = new StoryQuery
        {
            Identifier = "home",
            ResolveLinks = links,
            ResolveLinksLevel = linkLevel,
            ResolveLevel = relationLevel,
            ResolveLinksInRelations = linksInRelations,
            ResolveRelations = relations
        };

        Assert.Throws<ArgumentException>("query", () => StoryQueryValidator.Validate(single));
        Assert.Throws<ArgumentException>("query", () => StoriesQueryValidator.Validate(collection));
    }

    [Theory]
    [InlineData(null, nameof(StoriesQuery.ResolveRelations))]
    [InlineData(" ", nameof(StoriesQuery.ResolveRelations))]
    [InlineData("page.author,page.topics", nameof(StoriesQuery.ResolveRelations))]
    [InlineData("author", "query")]
    [InlineData("page.", "query")]
    [InlineData("page.author.name", "query")]
    public void RejectsInvalidRelationFieldEntries(string? field, string parameter)
    {
        var query = new StoriesQuery { ResolveRelations = [field!] };

        Assert.Throws<ArgumentException>(parameter, () => StoriesQueryValidator.Validate(query));
    }

    [Fact]
    public void RejectsNullRelationFields()
    {
        var query = new StoriesQuery { ResolveRelations = null! };

        Assert.Throws<ArgumentNullException>(
            nameof(StoriesQuery.ResolveRelations), () => StoriesQueryValidator.Validate(query));
    }

    [Fact]
    public void AcceptsRelationResolutionWithoutLinkResolution()
    {
        var query = new StoriesQuery { ResolveRelations = ["page.author"], ResolveLevel = 2 };

        StoriesQueryValidator.Validate(query);
    }

    [Fact]
    public void RejectsNullCollectionQueryBeforeReadingSortAndFilterOptions()
    {
        Assert.Throws<ArgumentNullException>("query", () => StoriesQueryValidator.Validate(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("name:desc")]
    [InlineData("name,slug")]
    [InlineData("name\n")]
    public void RejectsMalformedSortFields(string? field)
    {
        var query = new StoriesQuery { SortBy = [new(field!)] };

        Assert.ThrowsAny<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData((SortDirection)99, SortValueType.Default, SortNullPlacement.Default)]
    [InlineData(SortDirection.Ascending, (SortValueType)99, SortNullPlacement.Default)]
    [InlineData(SortDirection.Ascending, SortValueType.Default, (SortNullPlacement)99)]
    public void RejectsUndefinedSortingOptions(
        SortDirection direction, SortValueType valueType, SortNullPlacement nullPlacement)
    {
        var query = new StoriesQuery { SortBy = [new("name", direction, valueType, nullPlacement)] };

        Assert.Throws<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("title[is")]
    [InlineData("title]")]
    [InlineData("ti\ttle")]
    [InlineData("__or")]
    public void RejectsMalformedFilterFields(string? field)
    {
        var query = new StoriesQuery { Filters = [new(field!, FilterOperator.In, ["news"])] };

        Assert.ThrowsAny<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Fact]
    public void RejectsUndefinedFilterOperator()
    {
        var query = new StoriesQuery { Filters = [new("category", (FilterOperator)99, ["news"])] };

        Assert.Throws<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Fact]
    public void RejectsDuplicateFieldAndOperatorEvenWhenValuesDiffer()
    {
        var query = new StoriesQuery
        {
            Filters =
            [
                new("category", FilterOperator.In, ["news"]),
                new("category", FilterOperator.In, ["features"])
            ]
        };

        Assert.Throws<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(null)]
    [InlineData((object)new string[] { })]
    [InlineData((object)new string?[] { "news", null })]
    [InlineData((object)new string[] { "news", "" })]
    [InlineData((object)new string[] { "news", " " })]
    [InlineData((object)new string[] { "news,features" })]
    public void RejectsInvalidFilterValues(string[]? values)
    {
        var query = new StoriesQuery { Filters = [new("category", FilterOperator.In, values!)] };

        Assert.ThrowsAny<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("not_empty")]
    [InlineData("empty_array")]
    [InlineData("not_empty_array")]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("null")]
    [InlineData("not_null")]
    public void AcceptsSupportedIsValues(string value)
    {
        var query = new StoriesQuery { Filters = [new("featured", FilterOperator.Is, [value])] };

        StoriesQueryValidator.Validate(query);
    }

    [Theory]
    [InlineData((object)new string[] { "yes" })]
    [InlineData((object)new string[] { "TRUE" })]
    [InlineData((object)new string[] { "true", "false" })]
    public void RejectsUnsupportedIsValuesAndMultipleOperands(string[] values)
    {
        var query = new StoriesQuery { Filters = [new("featured", FilterOperator.Is, values)] };

        Assert.Throws<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(FilterOperator.GreaterThanDate, "2025-01-01 00:00", "2026-01-01 00:00")]
    [InlineData(FilterOperator.LessThanDate, "2025-01-01 00:00", "2026-01-01 00:00")]
    [InlineData(FilterOperator.GreaterThanInteger, "1", "2")]
    [InlineData(FilterOperator.LessThanInteger, "1", "2")]
    [InlineData(FilterOperator.GreaterThanFloat, "1.5", "2.5")]
    [InlineData(FilterOperator.LessThanFloat, "1.5", "2.5")]
    public void RejectsComparisonFiltersWithMoreThanOneOperand(FilterOperator comparison, string first, string second)
    {
        var query = new StoriesQuery { Filters = [new("value", comparison, [first, second])] };

        Assert.Throws<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData("headline[like]", FilterOperator.Like, new string[] { "news" })]
    [InlineData("__or", FilterOperator.In, new string[] { "news" })]
    [InlineData("category", (FilterOperator)99, new string[] { "news" })]
    [InlineData("category", FilterOperator.In, new string[] { })]
    [InlineData("category", FilterOperator.In, new string[] { "news,features" })]
    [InlineData("featured", FilterOperator.Is, new string[] { "yes" })]
    [InlineData("featured", FilterOperator.Is, new string[] { "true", "false" })]
    [InlineData("rank", FilterOperator.GreaterThanInteger, new string[] { "1", "2" })]
    public void OrFiltersEnforceExistingFieldOperatorAndValueRules(
        string field, FilterOperator filterOperator, string[] values)
    {
        var query = new StoriesQuery { AnyFilters = [new(field, filterOperator, values)] };

        Assert.Throws<ArgumentException>(() => StoriesQueryValidator.Validate(query));
    }

    [Fact]
    public void RejectsCombinedIdAndUuidLookup()
    {
        var query = new StoriesQuery
        {
            Ids = [1],
            Uuids = [Guid.Parse("00000000-0000-4000-8000-000000000001")]
        };

        Assert.Throws<ArgumentException>("query", () => StoriesQueryValidator.Validate(query));
    }

    [Fact]
    public void RejectsPreservingUuidOrderWithoutUuids()
    {
        var query = new StoriesQuery { Ids = [1], PreserveUuidOrder = true };

        Assert.Throws<ArgumentException>("query", () => StoriesQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExplicitSortingConflictsOnlyWithOrderedUuidLookup(bool preserveOrder)
    {
        var query = new StoriesQuery
        {
            Uuids = [Guid.Parse("00000000-0000-4000-8000-000000000001")],
            PreserveUuidOrder = preserveOrder,
            SortBy = [new("slug")]
        };

        var exception = Record.Exception(() => StoriesQueryValidator.Validate(query));

        if (preserveOrder)
        {
            Assert.Equal("query", Assert.IsType<ArgumentException>(exception).ParamName);
        }
        else
        {
            Assert.Null(exception);
        }
    }
}
