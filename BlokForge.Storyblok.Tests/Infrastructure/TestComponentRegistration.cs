using BlokForge.Storyblok.Tests.TestModels;

namespace BlokForge.Storyblok.Tests.Infrastructure;

internal static class TestComponentRegistration
{
    public static void RegisterPageComponents(StoryblokOptions options)
    {
        options.RegisterComponent<TestPage>("page");
        options.RegisterComponent<TestHero>("hero");
        options.RegisterComponent<TestTeaser>("teaser");
    }
}
