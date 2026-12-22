using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Tests.Infrastructure;
using BlokForge.Storyblok.Tests.TestModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BlokForge.Storyblok.Tests;

public sealed class StoryblokServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData("https://delivery.example.test/v2/cdn")]
    [InlineData("https://delivery.example.test/v2/cdn/")]
    [InlineData("  https://delivery.example.test/v2/cdn")]
    [InlineData("https://delivery.example.test/v2/cdn/  ")]
    [InlineData(" \thttps://delivery.example.test/v2/cdn\t ")]
    public async Task RegistrationConfiguresHttpClientAndComponentSerializer(string baseUrl)
    {
        using var handler = new StubHttpHandler(TestResponses.Read("home"));
        HttpClient? configuredHttpClient = null;
        var services = new ServiceCollection();
        services.AddStoryblok(options =>
        {
            options.AccessToken = "configured-token";
            options.BaseUrl = baseUrl;
            options.Timeout = TimeSpan.FromSeconds(17);
            TestComponentRegistration.RegisterPageComponents(options);
        });
        // Add configuration for the same typed client after the SDK configuration.
        services.AddHttpClient(nameof(IStoryblokClient))
            .ConfigurePrimaryHttpMessageHandler(() => handler)
            .ConfigureHttpClient(client => configuredHttpClient = client);
        using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<IStoryblokClient>();
        var story = await client.Story<Component>().WithSlug("home").LoadAsync();

        Assert.IsType<StoryblokClient>(client);
        Assert.NotNull(configuredHttpClient);
        Assert.Equal(new Uri("https://delivery.example.test/v2/cdn/"), configuredHttpClient.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(17), configuredHttpClient.Timeout);
        Assert.Equal("configured-token", provider.GetRequiredService<IOptions<StoryblokOptions>>().Value.AccessToken);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/v2/cdn/stories/home", request.Uri.AbsolutePath);
        Assert.Equal("https://delivery.example.test/v2/cdn/stories/home",
            request.Uri.GetLeftPart(UriPartial.Path));
        Assert.Equal("configured-token", QueryParameters.Decode(request.Uri.Query)["token"]);
        var page = Assert.IsType<TestPage>(story!.Content);
        Assert.IsType<TestHero>(page.Body[0]);
        Assert.IsType<TestTeaser>(page.Body[1]);
    }

    [Theory]
    [InlineData("", "https://delivery.example.test/", 5, "access token")]
    [InlineData(" ", "https://delivery.example.test/", 5, "access token")]
    [InlineData("fake-token", "relative/path", 5, "HTTPS")]
    [InlineData("fake-token", "http://delivery.example.test/", 5, "HTTPS")]
    [InlineData("fake-token", "  http://delivery.example.test/  ", 5, "HTTPS")]
    [InlineData("fake-token", "  https://delivery.example.test/?query=value  ", 5, "HTTPS")]
    [InlineData("fake-token", "https://delivery.example.test/?query=value", 5, "HTTPS")]
    [InlineData("fake-token", "https://delivery.example.test/#fragment", 5, "HTTPS")]
    [InlineData("fake-token", "https://delivery.example.test/", 0, "timeout")]
    [InlineData("fake-token", "https://delivery.example.test/", -1, "timeout")]
    [InlineData("fake-token", "https://delivery.example.test/", 2147484, "timeout")]
    public void InvalidConfigurationFailsOptionsValidation(
        string token, string baseUrl, int timeoutSeconds, string expectedFailure)
    {
        var services = new ServiceCollection();
        services.AddStoryblok(options =>
        {
            options.AccessToken = token;
            options.BaseUrl = baseUrl;
            options.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<StoryblokOptions>>().Value);

        Assert.Contains(exception.Failures,
            failure => failure.Contains(expectedFailure, StringComparison.OrdinalIgnoreCase));
    }
}
