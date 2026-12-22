using System.Text.Json;
using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Serialization;
using BlokForge.Storyblok.Tests.Infrastructure;
using BlokForge.Storyblok.Tests.TestModels;

namespace BlokForge.Storyblok.Tests.Serialization;

public sealed class ComponentJsonConverterTests
{
    private const string HeroJson = """
        {"component":"hero","_uid":"00000000-0000-4000-8000-000000000032","_editable":"editor","headline":"Welcome"}
        """;

    [Fact]
    public void DiscriminatorSelectsConcreteComponentAndPreservesMetadata()
    {
        var options = CreateOptions();

        var component = JsonSerializer.Deserialize<Component>(HeroJson, options);

        var hero = Assert.IsType<TestHero>(component);
        Assert.Equal("hero", hero.ComponentName);
        Assert.Equal(Guid.Parse("00000000-0000-4000-8000-000000000032"), hero.Uuid);
        Assert.Equal("editor", hero.Editable);
        Assert.Equal("Welcome", hero.Headline);
    }

    [Fact]
    public void DirectDeserializationBypassesDiscriminatorLookupForConcreteTypes()
    {
        var options = new JsonSerializerOptions();
        var converter = new ComponentJsonConverter(new Dictionary<string, Type>());
        options.Converters.Add(converter);

        var hero = JsonSerializer.Deserialize<TestHero>(HeroJson, options);

        Assert.False(converter.CanConvert(typeof(TestHero)));
        Assert.Equal("Welcome", hero!.Headline);
        Assert.Equal("hero", hero.ComponentName);
    }

    [Fact]
    public void StoryOfComponentDeserializesNestedPolymorphicCollections()
    {
        var json = TestResponses.Parse(TestResponses.Read("home")).Story;
        var options = CreateOptions();

        var story = json.Deserialize<Story<Component>>(options);

        var page = Assert.IsType<TestPage>(story!.Content);
        Assert.Collection(page.Body,
            item =>
            {
                var hero = Assert.IsType<TestHero>(item);
                Assert.Equal("Welcome", hero.Headline);
                var teaser = Assert.IsType<TestTeaser>(Assert.Single(hero.Children));
                Assert.Equal("Learn more", teaser.Headline);
            },
            item => Assert.Equal("Featured", Assert.IsType<TestTeaser>(item).Headline));
    }

    [Fact]
    public void StoryOfConcretePageStillDeserializesPolymorphicChildren()
    {
        var json = TestResponses.Parse(TestResponses.Read("home")).Story;
        var options = CreateOptions();

        var story = json.Deserialize<Story<TestPage>>(options);

        Assert.Equal("page", story!.Content.ComponentName);
        Assert.IsType<TestHero>(story.Content.Body[0]);
        Assert.IsType<TestTeaser>(story.Content.Body[1]);
    }

    [Fact]
    public void SerializingThroughBaseReferencePreservesConcretePropertiesOnRoundTrip()
    {
        var options = CreateOptions();
        Component original = new TestHero
        {
            ComponentName = "hero",
            Uuid = Guid.Parse("00000000-0000-4000-8000-000000000032"),
            Editable = "editor",
            Headline = "Welcome",
            Children = [new TestTeaser { ComponentName = "teaser", Headline = "Nested" }]
        };

        var json = JsonSerializer.Serialize(original, options);
        var roundTrip = JsonSerializer.Deserialize<Component>(json, options);

        using var document = JsonDocument.Parse(json);
        Assert.Equal("hero", document.RootElement.GetProperty("component").GetString());
        Assert.Equal("Welcome", document.RootElement.GetProperty("headline").GetString());
        var hero = Assert.IsType<TestHero>(roundTrip);
        Assert.Equal(original.Uuid, hero.Uuid);
        Assert.Equal(original.Editable, hero.Editable);
        Assert.Equal("Welcome", hero.Headline);
        Assert.Equal("Nested", Assert.IsType<TestTeaser>(Assert.Single(hero.Children)).Headline);
    }

    [Fact]
    public void ConverterDoesNotHandleUnrelatedModels()
    {
        var options = CreateOptions();

        var link = JsonSerializer.Deserialize<Multilink>("""{"linktype":"url","url":"/about"}""", options);

        Assert.Equal("/about", link!.Href);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"component":""}""")]
    [InlineData("""{"component":123}""")]
    [InlineData("""{"component":null}""")]
    [InlineData("""{"component":"unregistered"}""")]
    [InlineData("""{"component":"Hero"}""")]
    [InlineData("""{"component":"hero","headline":[]}""")]
    [InlineData("[]")]
    [InlineData("42")]
    public void InvalidPolymorphicComponentsThrowJsonException(string json)
    {
        var options = CreateOptions();

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Component>(json, options));
    }

    [Fact]
    public void JsonNullDeserializesToNullComponent()
    {
        var options = CreateOptions();

        var component = JsonSerializer.Deserialize<Component>("null", options);

        Assert.Null(component);
    }

    [Fact]
    public void RepeatedAccessReturnsTheSameSerializerOptions()
    {
        var options = new StoryblokOptions();

        var first = options.GetSerializerOptions();
        var second = options.GetSerializerOptions();

        Assert.Same(first, second);
    }

    [Fact]
    public void DistinctConfigurationsKeepSeparateSerializerOptionsAndComponentMappings()
    {
        var first = new StoryblokOptions();
        first.RegisterComponent<TestHero>("hero");
        var second = new StoryblokOptions();
        second.RegisterComponent<TestTeaser>("hero");

        var firstSerializer = first.GetSerializerOptions();
        var secondSerializer = second.GetSerializerOptions();

        Assert.NotSame(firstSerializer, secondSerializer);
        Assert.IsType<TestHero>(JsonSerializer.Deserialize<Component>(HeroJson, firstSerializer));
        Assert.IsType<TestTeaser>(JsonSerializer.Deserialize<Component>(HeroJson, secondSerializer));
    }

    [Fact]
    public void RegisteringTheSameTypeAndNameTwicePreservesTheSerializerCache()
    {
        var options = new StoryblokOptions();
        options.RegisterComponent<TestHero>("hero");
        var serializer = options.GetSerializerOptions();

        options.RegisterComponent<TestHero>("hero");

        var registration = Assert.Single(options.Components);
        Assert.Equal("hero", registration.Key);
        Assert.Equal(typeof(TestHero), registration.Value);
        Assert.Same(serializer, options.GetSerializerOptions());
    }

    [Fact]
    public void NewRegistrationReplacesTheCacheAndPreservesThePreviousComponentMapping()
    {
        const string teaserJson = """{"component":"teaser","headline":"Learn more"}""";
        var options = new StoryblokOptions();
        options.RegisterComponent<TestHero>("hero");
        var previous = options.GetSerializerOptions();
        Assert.IsType<TestHero>(JsonSerializer.Deserialize<Component>(HeroJson, previous));

        options.RegisterComponent<TestTeaser>("teaser");
        var current = options.GetSerializerOptions();

        Assert.NotSame(previous, current);
        Assert.Same(current, options.GetSerializerOptions());
        Assert.IsType<TestHero>(JsonSerializer.Deserialize<Component>(HeroJson, previous));
        Assert.IsType<TestHero>(JsonSerializer.Deserialize<Component>(HeroJson, current));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Component>(teaserJson, previous));
        Assert.Equal("Learn more",
            Assert.IsType<TestTeaser>(JsonSerializer.Deserialize<Component>(teaserJson, current)).Headline);
    }

    [Fact]
    public async Task ConcurrentFirstAccessReturnsOneSharedSerializerOptionsInstance()
    {
        var options = new StoryblokOptions();
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var readers = Enumerable.Range(0, 16).Select(async _ =>
        {
            await start.Task.ConfigureAwait(false);
            return options.GetSerializerOptions();
        }).ToArray();

        start.SetResult();
        var results = await Task.WhenAll(readers);

        var cached = options.GetSerializerOptions();
        Assert.All(results, result => Assert.Same(cached, result));
    }

    [Fact]
    public void ConflictingRegistrationThrowsAndKeepsOriginalMapping()
    {
        var options = new StoryblokOptions();
        options.RegisterComponent<TestHero>("hero");

        Assert.Throws<InvalidOperationException>(() => options.RegisterComponent<TestTeaser>("hero"));
        Assert.Equal(typeof(TestHero), options.Components["hero"]);
    }

    [Fact]
    public void ComponentTechnicalNamesAreCaseSensitive()
    {
        var options = new StoryblokOptions();
        options.RegisterComponent<TestHero>("hero");
        options.RegisterComponent<TestTeaser>("Hero");
        var serializer = new JsonSerializerOptions();
        serializer.Converters.Add(new ComponentJsonConverter(options.Components));

        var lower = JsonSerializer.Deserialize<Component>("""{"component":"hero"}""", serializer);
        var upper = JsonSerializer.Deserialize<Component>("""{"component":"Hero"}""", serializer);

        Assert.IsType<TestHero>(lower);
        Assert.IsType<TestTeaser>(upper);
    }

    [Fact]
    public void AbstractComponentRegistrationThrows()
    {
        var options = new StoryblokOptions();

        Assert.Throws<ArgumentException>(() => options.RegisterComponent<Component>("abstract"));
        Assert.Empty(options.Components);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t")]
    public void BlankTechnicalNamesAreRejected(string name)
    {
        var options = new StoryblokOptions();

        Assert.Throws<ArgumentException>(() => options.RegisterComponent<TestHero>(name));
        Assert.Empty(options.Components);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new StoryblokOptions();
        TestComponentRegistration.RegisterPageComponents(options);
        var serializer = new JsonSerializerOptions();
        serializer.Converters.Add(new ComponentJsonConverter(options.Components));
        return serializer;
    }
}
