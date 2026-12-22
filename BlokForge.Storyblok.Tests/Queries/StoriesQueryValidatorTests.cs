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
}
