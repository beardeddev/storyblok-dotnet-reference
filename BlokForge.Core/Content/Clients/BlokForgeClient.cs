using BlokForge.Storyblok;
using BlokForge.Storyblok.Models;
using BlokForge.Storyblok.Queries;

namespace BlokForge.Core.Content.Clients;

public class BlokForgeClient(IStoryblokClient client) : IBlokForgeClient
{
    public Task<Story<T>?> GetStoryAsync<T>(StoryQuery query, CancellationToken cancellationToken = default)
    {
        return client.GetStoryAsync<T>(query, cancellationToken);
    }
}