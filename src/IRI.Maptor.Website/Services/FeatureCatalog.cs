using System.Text.Json;

namespace IRI.Maptor.Website.Services;

/// <summary>A group of the Features page ("Formats"): its anchor id, heading, one-line lead and items.</summary>
public sealed class FeatureGroup
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Lead { get; set; }
    public List<FeatureItem> Items { get; set; } = [];
}

/// <summary>One item of the Features page: a title, one line, and the doc page it opens.</summary>
public sealed class FeatureItem
{
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string Slug { get; set; } = "";
}

/// <summary>
/// Reads the Features page's list, Content/features/{culture}.json, once at startup. A culture without a file
/// gets the default culture's list. The list is hand-written (not ingested), so adding a feature is one entry
/// in each culture's file.
/// </summary>
public sealed class FeatureCatalog
{
    private readonly Dictionary<string, IReadOnlyList<FeatureGroup>> _byCulture = new(StringComparer.OrdinalIgnoreCase);
    private readonly SiteOptions _options;

    public FeatureCatalog(IWebHostEnvironment env, SiteOptions options, ILogger<FeatureCatalog> logger)
    {
        _options = options;
        var json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        foreach (var culture in options.Cultures)
        {
            var path = Path.Combine(env.ContentRootPath, "Content", "features", culture + ".json");
            if (!File.Exists(path)) continue;

            var file = JsonSerializer.Deserialize<FeatureFile>(File.ReadAllText(path), json);
            _byCulture[culture] = file?.Groups ?? [];
            logger.LogInformation("Features ({Culture}): {Groups} groups, {Items} items", culture,
                _byCulture[culture].Count, _byCulture[culture].Sum(g => g.Items.Count));
        }
    }

    public IReadOnlyList<FeatureGroup> Groups(string culture) =>
        _byCulture.TryGetValue(culture, out var groups) ? groups
        : _byCulture.TryGetValue(_options.DefaultCulture, out var fallback) ? fallback
        : [];

    private sealed class FeatureFile
    {
        public List<FeatureGroup> Groups { get; set; } = [];
    }
}
