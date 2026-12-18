using System.Text.Json;
using Markdig;

namespace IRI.Maptor.Website.Services;

/// <summary>One Markdown document: front matter + rendered HTML.</summary>
public sealed class ContentPage
{
    public required string Culture { get; init; }
    /// <summary>Route slug below the culture, e.g. "docs/core/graph/search" or "pages/getting-started".</summary>
    public required string Slug { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? SourcePath { get; init; }
    public string? NuGetId { get; init; }
    public string Kind { get; init; } = "page";       // page | package | topic | sample | tier
    public string? Tier { get; init; }                // core | infrastructure | presentation | samples
    public required string Html { get; init; }
    /// <summary>True when the requested culture had no file and the English page was served.</summary>
    public bool IsFallback { get; init; }
}

/// <summary>An entry of Content/index.json, written by the ingest tool.</summary>
public sealed class ContentIndexEntry
{
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Kind { get; set; } = "";
    public string? Tier { get; set; }
    public string? NuGetId { get; set; }
    public string? SourcePath { get; set; }
    public string? Summary { get; set; }
}

/// <summary>
/// Loads Content/{culture}/**/*.md once at startup, renders them with Markdig and keeps the HTML
/// in memory. Static SSR pages then only look up a dictionary. A missing culture falls back to English.
/// </summary>
public sealed class ContentService
{
    private readonly Dictionary<(string culture, string slug), ContentPage> _pages = new();
    private readonly SiteOptions _options;
    private readonly string _assetsRoot;

    public IReadOnlyList<ContentIndexEntry> Index { get; }

    public ContentService(IWebHostEnvironment env, SiteOptions options, ILogger<ContentService> logger)
    {
        _options = options;
        _assetsRoot = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "content");

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()          // tables, footnotes, task lists, auto identifiers, ...
            .UseYamlFrontMatter()
            .Build();

        var root = Path.Combine(env.ContentRootPath, "Content");

        foreach (var culture in options.Cultures)
        {
            var dir = Path.Combine(root, culture);
            if (!Directory.Exists(dir)) continue;

            foreach (var file in Directory.EnumerateFiles(dir, "*.md", SearchOption.AllDirectories))
            {
                var page = Load(file, culture, dir, pipeline);
                _pages[(culture, page.Slug)] = page;
            }
        }

        var indexPath = Path.Combine(root, "index.json");
        Index = File.Exists(indexPath)
            ? JsonSerializer.Deserialize<List<ContentIndexEntry>>(File.ReadAllText(indexPath), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? []
            : [];

        logger.LogInformation("Content loaded: {Pages} pages, {Index} index entries", _pages.Count, Index.Count);
    }

    public ContentPage? Get(string culture, string slug)
    {
        slug = slug.Trim('/').ToLowerInvariant();

        if (_pages.TryGetValue((culture, slug), out var page))
            return page;

        if (!string.Equals(culture, _options.DefaultCulture, StringComparison.OrdinalIgnoreCase)
            && _pages.TryGetValue((_options.DefaultCulture, slug), out var fallback))
        {
            return new ContentPage
            {
                Culture = culture, Slug = fallback.Slug, Title = fallback.Title, Description = fallback.Description,
                SourcePath = fallback.SourcePath, NuGetId = fallback.NuGetId, Kind = fallback.Kind, Tier = fallback.Tier,
                Html = fallback.Html.Replace($"/{_options.DefaultCulture}/docs/", $"/{culture}/docs/").Replace($"href=\"/{_options.DefaultCulture}/\"", $"href=\"/{culture}/\""),
                IsFallback = true,
            };
        }

        return null;
    }

    public IEnumerable<ContentIndexEntry> ByKind(string kind) => Index.Where(e => e.Kind == kind);

    /// <summary>The index entry of a page, or null when the ingest did not produce it.</summary>
    public ContentIndexEntry? Find(string slug) =>
        Index.FirstOrDefault(e => e.Slug.Equals(slug.Trim('/'), StringComparison.OrdinalIgnoreCase));

    /// <summary>The site address of a page's screenshot.png, or null when it has none.</summary>
    public string? ScreenshotOf(ContentIndexEntry entry) =>
        HasScreenshot(entry) ? $"/content/{entry.Slug}/screenshot.png" : null;

    /// <summary>
    /// Whether the sample has a screenshot.png among the ingested assets. A sample whose README shows no
    /// screenshot has none, and its card is then drawn without a picture instead of with a broken one.
    /// </summary>
    public bool HasScreenshot(ContentIndexEntry entry)
        => File.Exists(Path.Combine(_assetsRoot, entry.Slug.Replace('/', Path.DirectorySeparatorChar), "screenshot.png"));

    /// <summary>
    /// The samples of the home page: the ones named in <see cref="SiteOptions.FeaturedSamples"/>, in that order,
    /// as far as they exist and have a screenshot. When none is named (or none is found) the first three
    /// samples with a screenshot are shown, so the section is never empty.
    /// </summary>
    public IReadOnlyList<ContentIndexEntry> FeaturedSamples()
    {
        var samples = ByKind("sample").Where(s => s.Slug.Contains("/samples/") && HasScreenshot(s)).ToList();

        var featured = _options.FeaturedSamples
            .Select(name => samples.FirstOrDefault(s => s.Slug.EndsWith("/samples/" + name, StringComparison.OrdinalIgnoreCase)))
            .Where(s => s is not null)
            .Select(s => s!)
            .Distinct()
            .ToList();

        return featured.Count > 0 ? featured : samples.Take(3).ToList();
    }

    /// <summary>The site address of the page's video (the first one among its ingested assets), or null.</summary>
    public string? VideoOf(ContentIndexEntry entry)
    {
        var folder = Path.Combine(_assetsRoot, entry.Slug.Replace('/', Path.DirectorySeparatorChar));

        var file = Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder).OrderBy(f => f, StringComparer.Ordinal)
                .FirstOrDefault(f => Path.GetExtension(f).ToLowerInvariant() is ".mp4" or ".webm")
            : null;

        return file is null ? null : $"/content/{entry.Slug}/{Uri.EscapeDataString(Path.GetFileName(file))}";
    }

    /// <summary>Whether the page has a video among its ingested assets; its card then shows a play mark.</summary>
    public bool HasVideo(ContentIndexEntry entry)
    {
        var folder = Path.Combine(_assetsRoot, entry.Slug.Replace('/', Path.DirectorySeparatorChar));

        return Directory.Exists(folder)
            && Directory.EnumerateFiles(folder).Any(f => Path.GetExtension(f).ToLowerInvariant() is ".mp4" or ".webm");
    }

    public IEnumerable<ContentIndexEntry> Children(string slug)
    {
        var prefix = slug.Trim('/') + "/";
        return Index.Where(e => e.Slug.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                             && !e.Slug[prefix.Length..].Contains('/'))
                    .OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase);
    }

    private static ContentPage Load(string file, string culture, string cultureDir, MarkdownPipeline pipeline)
    {
        var text = File.ReadAllText(file);
        var (meta, body) = SplitFrontMatter(text);

        var slug = Path.GetRelativePath(cultureDir, file)
            .Replace('\\', '/')
            [..^3]                                // strip .md
            .ToLowerInvariant();

        if (slug.EndsWith("/index")) slug = slug[..^6];

        var title = meta.GetValueOrDefault("title") ?? FirstHeading(body) ?? slug;

        return new ContentPage
        {
            Culture = culture,
            Slug = slug,
            Title = title,
            Description = meta.GetValueOrDefault("description"),
            SourcePath = meta.GetValueOrDefault("source"),
            NuGetId = meta.GetValueOrDefault("nuget"),
            Kind = meta.GetValueOrDefault("kind") ?? "page",
            Tier = meta.GetValueOrDefault("tier"),
            Html = Localize(Markdown.ToHtml(body, pipeline), culture),
        };
    }

    /// <summary>Ingested pages link to "/docs/..." and "/" without a culture; point them at the page's culture.</summary>
    private static string Localize(string html, string culture) =>
        html.Replace("href=\"/docs/", $"href=\"/{culture}/docs/")
            .Replace("href=\"/\"", $"href=\"/{culture}/\"");

    /// <summary>Minimal "key: value" front matter between two '---' lines; no YAML library needed.</summary>
    private static (Dictionary<string, string> meta, string body) SplitFrontMatter(string text)
    {
        var meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var normalized = text.Replace("\r\n", "\n");

        if (!normalized.StartsWith("---\n")) return (meta, text);

        var end = normalized.IndexOf("\n---", 4, StringComparison.Ordinal);
        if (end < 0) return (meta, text);

        foreach (var line in normalized[4..end].Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            meta[line[..colon].Trim()] = line[(colon + 1)..].Trim().Trim('"');
        }

        var bodyStart = normalized.IndexOf('\n', end + 1);
        return (meta, bodyStart < 0 ? string.Empty : normalized[(bodyStart + 1)..]);
    }

    private static string? FirstHeading(string body)
    {
        foreach (var line in body.Split('\n'))
        {
            var t = line.TrimStart();
            if (t.StartsWith("# ")) return t[2..].Trim();
        }
        return null;
    }
}
