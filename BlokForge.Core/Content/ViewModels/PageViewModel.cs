using Adliance.Storyblok;
using BlokForge.Core.Content.Components;
using BlokForge.Core.Content.Components.System;

namespace BlokForge.Core.Content.ViewModels;

public class PageViewModel
{
    public required PageComponent Content { get; init; }
    
    public required SiteSettings Settings { get; init; }
    
    public StoryblokStory? MainNavigation { get; init; }
    
    public StoryblokStory? FooterNavigation { get; init; }
}