using Adliance.Storyblok;

namespace BlokForge.Core.Content.Clients;

public interface IBlokForgeClient
{
    StoryblokStoryQuery Story();
}