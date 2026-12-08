using BlokForge.Core.Content.Components;
using BlokForge.Core.Content.Components.System;
using BlokForge.Storyblok.Models;

namespace BlokForge.Core.Content.ViewModels;

public class PageViewModel
{
    public required PageComponent Content { get; init; }
    
    public required SiteSettings Settings { get; init; }
    
    public Navigation MainNavigation => Settings.MainNavigation;
    
    public Navigation FooterNavigation => Settings.FooterNavigation;
}