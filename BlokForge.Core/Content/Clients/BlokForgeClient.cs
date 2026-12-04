using Adliance.Storyblok;
using Adliance.Storyblok.Clients;

namespace BlokForge.Core.Content.Clients;

public class BlokForgeClient : IBlokForgeClient
{
    private readonly StoryblokStoryClient _storyblokClient;

    public BlokForgeClient(StoryblokStoryClient client)
    {
        _storyblokClient = client;
    }

    public StoryblokStoryQuery Story() => new (_storyblokClient);
}