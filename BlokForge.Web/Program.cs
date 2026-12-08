using BlokForge.Core.Content.Clients;
using BlokForge.Core.Content.Components;
using BlokForge.Core.Content.Components.System;
using BlokForge.Core.Content.Factories;
using BlokForge.Core.Content.Services;
using BlokForge.Storyblok;
using BlokForge.Core.ViewComponents;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>();
}

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddStoryblok(options =>
{
    options.AccessToken =
        builder.Configuration["Storyblok:AccessToken"]
        ?? throw new InvalidOperationException(
            "Storyblok access token is not configured.");
    
    options.RegisterComponent<Hero>("hero");
    options.RegisterComponent<PageComponent>("page");
    options.RegisterComponent<Navigation>("navigation");
    options.RegisterComponent<NavigationItem>("navigation_item");
    options.RegisterComponent<SiteSettings>("settings");
});

builder.Services.AddTransient<IBlokForgeClient, BlokForgeClient>();
builder.Services.AddTransient<IPageService, PageService>();
builder.Services.AddTransient<ISiteSettingsService, SiteSettingsService>();
builder.Services.AddTransient<IPageFactory, PageFactory>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

// app.MapGet("/", async () =>
// {
//     var client = app.Services.GetRequiredService<IStoryblokClient>();
//     return await client.Story<JsonObject>()
//         .WithSlug("_system/_settings")
//         .WithVersion(StoryVersion.Published)
//         .ResolveRelations(
//             "settings.main_navigation",
//             "settings.footer_navigation")
//         .ResolveLinks(LinkResolution.Url)
//         .ResolveLinksInRelations()
//         .LoadAsync();
// });

app.Run();
