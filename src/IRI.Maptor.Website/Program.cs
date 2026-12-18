using System.Globalization;
using IRI.Maptor.Website.Components;
using IRI.Maptor.Website.Services;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

var siteOptions = builder.Configuration.GetSection("Site").Get<SiteOptions>() ?? new SiteOptions();
siteOptions.Normalise();
builder.Services.AddSingleton(siteOptions);

// UI strings live in Resources/Site.resx (+ Site.fa.resx); Markdown content in Content/{culture}/.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ContentService>();
builder.Services.AddSingleton<FeatureCatalog>();
builder.Services.AddSingleton<SitemapWriter>();
builder.Services.AddSingleton<MaptorVersion>();
builder.Services.AddSingleton<AssetVersion>();
builder.Services.AddRazorComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();

// 1. "/" and any path without a culture prefix -> redirect to /{culture}/... (cookie, then Accept-Language, then default)
app.UseMiddleware<CultureRedirectMiddleware>();

app.UseRouting();

// 2. The first path segment *is* the culture; make it the request culture so resx + dates + RTL follow it.
var supported = siteOptions.Cultures.Select(c => new CultureInfo(c)).ToList();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(siteOptions.DefaultCulture),
    SupportedCultures = supported,
    SupportedUICultures = supported,
    RequestCultureProviders = [new PathCultureProvider(siteOptions)],
});

app.UseAntiforgery();

static string BaseUrl(HttpRequest r) => $"{r.Scheme}://{r.Host}{r.PathBase}";
app.MapGet("/sitemap.xml", (HttpRequest r, SitemapWriter w) => Results.Text(w.Sitemap(BaseUrl(r)), "application/xml"));
app.MapGet("/robots.txt", (HttpRequest r) => Results.Text(SitemapWriter.Robots(BaseUrl(r)), "text/plain"));

app.MapRazorComponents<App>();

app.Run();
