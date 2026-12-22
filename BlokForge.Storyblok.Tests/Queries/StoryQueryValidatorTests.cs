using System.Globalization;
using BlokForge.Storyblok.Queries;

namespace BlokForge.Storyblok.Tests.Queries;

public sealed class StoryQueryValidatorTests
{
    [Theory]
    [InlineData("home")]
    [InlineData("news/stories/latest")]
    [InlineData("articles/café")]
    [InlineData("home/")]
    [InlineData("_system/_settings")]
    [InlineData("motorcycles/manufacturers/")]
    [InlineData("articles/version-2.0")]
    public void AcceptsValidSlugs(string slug)
    {
        var query = new StoryQuery { Identifier = slug, FindBy = StoryFindBy.Slug };

        StoryQueryValidator.Validate(query);
    }

    [Fact]
    public void RejectsNullQuery()
    {
        Assert.Throws<ArgumentNullException>(() => StoryQueryValidator.Validate(null!));
    }

    [Fact]
    public void RejectsNullIdentifier()
    {
        var query = new StoryQuery { Identifier = null! };

        Assert.Throws<ArgumentNullException>(() => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("news/./home")]
    [InlineData("news/../home")]
    [InlineData("news/..")]
    [InlineData(@"news\home")]
    [InlineData("news/ho\u0000me")]
    [InlineData("news/ho\nme")]
    public void RejectsInvalidSlugs(string slug)
    {
        var query = new StoryQuery { Identifier = slug, FindBy = StoryFindBy.Slug };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("123")]
    [InlineData("00123")]
    [InlineData("2147483648")]
    [InlineData("9223372036854775807")]
    public void AcceptsPositiveInt64Identifiers(string identifier)
    {
        var query = new StoryQuery { Identifier = identifier, FindBy = StoryFindBy.Id };

        StoryQueryValidator.Validate(query);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("12.3")]
    [InlineData("9223372036854775808")]
    [InlineData("123\u0000")]
    [InlineData("\u0000123")]
    [InlineData("12\u00003")]
    [InlineData("123\u0000\u0000")]
    [InlineData("123 ")]
    [InlineData(" 123")]
    [InlineData("123\t")]
    [InlineData("+123")]
    [InlineData("١٢٣")]
    [InlineData("１２３")]
    public void RejectsInvalidNumericIdentifiers(string identifier)
    {
        var query = new StoryQuery { Identifier = identifier, FindBy = StoryFindBy.Id };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("fr-FR")]
    public void NumericIdentifierValidationIsCultureIndependent(string cultureName)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var culture = CultureInfo.GetCultureInfo(cultureName);
        var query = new StoryQuery { Identifier = "1234", FindBy = StoryFindBy.Id };

        try
        {
            CultureInfo.CurrentCulture = culture;
            var localized = query with { Identifier = 1234.ToString("N0", culture) };

            StoryQueryValidator.Validate(query);
            Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(localized));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData("12345678-1234-4abc-8def-123456789abc")]
    [InlineData("12345678-1234-4ABC-8DEF-123456789ABC")]
    public void AcceptsUuidInDFormat(string identifier)
    {
        var query = new StoryQuery { Identifier = identifier, FindBy = StoryFindBy.Uuid };

        StoryQueryValidator.Validate(query);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("not-a-uuid")]
    [InlineData("1234567812344abc8def123456789abc")]
    [InlineData("{12345678-1234-4abc-8def-123456789abc}")]
    [InlineData("(12345678-1234-4abc-8def-123456789abc)")]
    [InlineData("{0x12345678,0x1234,0x4abc,{0x8d,0xef,0x12,0x34,0x56,0x78,0x9a,0xbc}}")]
    public void RejectsEmptyMalformedAndNonDUuids(string identifier)
    {
        var query = new StoryQuery { Identifier = identifier, FindBy = StoryFindBy.Uuid };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(StoryVersion.Published)]
    [InlineData(StoryVersion.Draft)]
    public void AcceptsDefinedStoryVersions(StoryVersion version)
    {
        var query = new StoryQuery { Identifier = "home", Version = version };

        StoryQueryValidator.Validate(query);
    }

    [Theory]
    [InlineData(LinkResolution.None)]
    [InlineData(LinkResolution.Url)]
    [InlineData(LinkResolution.Link)]
    [InlineData(LinkResolution.Story)]
    public void AcceptsDefinedLinkResolutionModes(LinkResolution mode)
    {
        var query = new StoryQuery { Identifier = "home", ResolveLinks = mode };

        StoryQueryValidator.Validate(query);
    }

    [Fact]
    public void RejectsUndefinedLookupMode()
    {
        var query = new StoryQuery { Identifier = "home", FindBy = (StoryFindBy)99 };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Fact]
    public void RejectsUndefinedStoryVersion()
    {
        var query = new StoryQuery { Identifier = "home", Version = (StoryVersion)99 };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Fact]
    public void RejectsUndefinedLinkResolutionMode()
    {
        var query = new StoryQuery { Identifier = "home", ResolveLinks = (LinkResolution)99 };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(2)]
    public void AcceptsSupportedLinkResolutionLevels(int? level)
    {
        var query = new StoryQuery { Identifier = "home", ResolveLinks = LinkResolution.Url, ResolveLinksLevel = level };

        StoryQueryValidator.Validate(query);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(3)]
    public void RejectsUnsupportedLinkResolutionLevels(int level)
    {
        var query = new StoryQuery { Identifier = "home", ResolveLinks = LinkResolution.Url, ResolveLinksLevel = level };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(2)]
    public void AcceptsSupportedRelationLevelsWithoutLinkResolution(int? level)
    {
        var query = new StoryQuery
        {
            Identifier = "home",
            ResolveRelations = ["page.author"],
            ResolveLevel = level,
            ResolveLinks = LinkResolution.None
        };

        StoryQueryValidator.Validate(query);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void RejectsUnsupportedRelationResolutionLevels(int level)
    {
        var query = new StoryQuery { Identifier = "home", ResolveRelations = ["page.author"], ResolveLevel = level };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData(LinkResolution.None, true)]
    [InlineData(LinkResolution.Url, false)]
    [InlineData(LinkResolution.None, false)]
    public void LinkResolutionInRelationsRequiresBothPrerequisites(LinkResolution mode, bool hasFields)
    {
        var query = new StoryQuery
        {
            Identifier = "home",
            ResolveLinksInRelations = true,
            ResolveLinks = mode,
            ResolveRelations = hasFields ? ["page.author"] : []
        };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    [Fact]
    public void AcceptsLinkResolutionInRelationsWhenBothPrerequisitesArePresent()
    {
        var query = new StoryQuery
        {
            Identifier = "home",
            ResolveLinksInRelations = true,
            ResolveLinks = LinkResolution.Url,
            ResolveRelations = ["page.author"]
        };

        StoryQueryValidator.Validate(query);
    }

    [Fact]
    public void AcceptsEmptyFieldCollections()
    {
        var query = new StoryQuery
        {
            Identifier = "home",
            ResolveRelations = [],
            IncludingFields = [],
            ExcludingFields = [],
            ExcludingStoryFields = []
        };

        StoryQueryValidator.Validate(query);
    }

    [Fact]
    public void AcceptsIndividualFieldsAndAllowsIncludingAndExcludingFieldsTogether()
    {
        var query = new StoryQuery
        {
            Identifier = "home",
            ResolveRelations = ["settings.main_navigation", "page.author"],
            IncludingFields = ["title", "body"],
            ExcludingFields = ["image"],
            ExcludingStoryFields = ["alternates"]
        };

        StoryQueryValidator.Validate(query);
    }

    public static TheoryData<string, string?> InvalidFieldEntries
    {
        get
        {
            var cases = new TheoryData<string, string?>();
            string[] properties =
            [
                nameof(StoryQuery.ResolveRelations),
                nameof(StoryQuery.IncludingFields),
                nameof(StoryQuery.ExcludingFields),
                nameof(StoryQuery.ExcludingStoryFields)
            ];

            foreach (var property in properties)
            {
                cases.Add(property, null);
                cases.Add(property, "");
                cases.Add(property, " \t");
                cases.Add(property, "page.author,page.topic");
            }

            return cases;
        }
    }

    [Theory]
    [InlineData(nameof(StoryQuery.ResolveRelations))]
    [InlineData(nameof(StoryQuery.IncludingFields))]
    [InlineData(nameof(StoryQuery.ExcludingFields))]
    [InlineData(nameof(StoryQuery.ExcludingStoryFields))]
    public void RejectsNullFieldCollections(string property)
    {
        var query = QueryWithFields(property, null!);

        Assert.Throws<ArgumentNullException>(property, () => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [MemberData(nameof(InvalidFieldEntries))]
    public void RejectsInvalidEntriesInEachFieldCollection(string property, string? entry)
    {
        var query = QueryWithFields(property, [entry!]);

        Assert.Throws<ArgumentException>(property, () => StoryQueryValidator.Validate(query));
    }

    [Theory]
    [InlineData("author")]
    [InlineData(".author")]
    [InlineData("page.")]
    [InlineData(" .author")]
    [InlineData("page. ")]
    [InlineData("page..author")]
    [InlineData("page.author.name")]
    public void RequiresExactlyOneComponentAndFieldInRelationNotation(string relation)
    {
        var query = new StoryQuery { Identifier = "home", ResolveRelations = [relation] };

        Assert.Throws<ArgumentException>(() => StoryQueryValidator.Validate(query));
    }

    private static StoryQuery QueryWithFields(string property, IReadOnlyList<string> fields)
    {
        var query = new StoryQuery { Identifier = "home" };

        return property switch
        {
            nameof(StoryQuery.ResolveRelations) => query with { ResolveRelations = fields },
            nameof(StoryQuery.IncludingFields) => query with { IncludingFields = fields },
            nameof(StoryQuery.ExcludingFields) => query with { ExcludingFields = fields },
            nameof(StoryQuery.ExcludingStoryFields) => query with { ExcludingStoryFields = fields },
            _ => throw new ArgumentOutOfRangeException(nameof(property))
        };
    }
}
