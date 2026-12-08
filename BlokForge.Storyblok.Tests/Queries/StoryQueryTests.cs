using BlokForge.Storyblok.Queries;

namespace BlokForge.Storyblok.Tests.Queries;

public sealed class StoryQueryTests
{
    [Fact]
    public void NewQueryDefaultsToPublishedSlugWithoutOptionalParameters()
    {
        var query = new StoryQuery { Identifier = "home" };

        Assert.Equal(StoryVersion.Published, query.Version);
        Assert.Equal(StoryFindBy.Slug, query.FindBy);
        Assert.Equal(LinkResolution.None, query.ResolveLinks);
        Assert.False(query.ResolveLinksInRelations);
        Assert.False(query.ResolveAssets);
        Assert.False(query.WithTaxonomyTerms);
        Assert.Empty(query.ResolveRelations);
        Assert.Empty(query.IncludingFields);
        Assert.Empty(query.ExcludingFields);
        Assert.Empty(query.ExcludingStoryFields);
        Assert.Null(query.ResolveLinksLevel);
        Assert.Null(query.ResolveLevel);
        Assert.Null(query.FromRelease);
        Assert.Null(query.ContentType);
        Assert.Null(query.CacheVersion);
        Assert.Null(query.Language);
        Assert.Null(query.FallbackLanguage);
        Assert.Null(query.ResolveExperimentVariants);
    }

    [Fact]
    public void RecordCopyChangesOnlyTheSpecifiedProperty()
    {
        var original = new StoryQuery
        {
            Identifier = "news/home",
            ResolveRelations = ["page.author"],
            ResolveAssets = true,
            Language = "uk"
        };

        var draft = original with { Version = StoryVersion.Draft };

        Assert.Equal(StoryVersion.Draft, draft.Version);
        Assert.Equal(StoryVersion.Published, original.Version);
        Assert.Equal(original, draft with { Version = original.Version });
    }
}
