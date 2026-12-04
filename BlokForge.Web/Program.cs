using Adliance.Storyblok.Extensions;
using BlokForge.Core.Content.Clients;
using BlokForge.Core.Content.Factories;
using BlokForge.Core.Content.Services;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>();
}

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddStoryblok(builder.Configuration.GetSection("Storyblok"), options =>
{
    options.HandleRootWithSlug = "home";
    options.SupportedCultures = ["en"];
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


app.Run();
