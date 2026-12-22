using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BlokForge.Storyblok;

/// <summary>
/// Provides dependency injection registration for the Storyblok client.
/// </summary>
public static class StoryblokServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Storyblok Content Delivery API client
    /// and its configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Client configuration delegate.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddStoryblok(
        this IServiceCollection services,
        Action<StoryblokOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<StoryblokOptions>()
            .Configure(configure)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.AccessToken),
                "A Storyblok access token is required.")
            .Validate(
                options => Uri.TryCreate(
                               options.BaseUrl, UriKind.Absolute, out var uri)
                           && uri.Scheme == Uri.UriSchemeHttps
                           && string.IsNullOrEmpty(uri.Query)
                           && string.IsNullOrEmpty(uri.Fragment),
                "A valid HTTPS Storyblok base URL is required.")
            .Validate(
                options => options.Timeout > TimeSpan.Zero
                           && options.Timeout <= TimeSpan.FromMilliseconds(int.MaxValue),
                "The HTTP timeout must be positive and at most 2147483647 milliseconds.")
            .ValidateOnStart();

        services.AddHttpClient<IStoryblokClient, StoryblokClient>(
                (provider, client) =>
                {
                    var options = provider
                        .GetRequiredService<IOptions<StoryblokOptions>>()
                        .Value;

                    client.BaseAddress = new Uri(
                        options.BaseUrl.Trim().TrimEnd('/') + "/");

                    client.Timeout = options.Timeout;
                })
            .RemoveAllLoggers();

        return services;
    }
}