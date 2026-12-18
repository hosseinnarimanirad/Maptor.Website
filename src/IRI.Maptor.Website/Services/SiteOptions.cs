namespace IRI.Maptor.Website.Services;

public sealed class SiteOptions
{
    public string Name { get; set; } = "Maptor";
    public string GitHubUrl { get; set; } = "https://github.com/hosseinnarimanirad/Maptor";
    public string NuGetSearchUrl { get; set; } = "https://www.nuget.org/packages?q=IRI.Maptor";
    /// <summary>The newest gallery for Windows: the asset of the latest release whose name has no version in it.</summary>
    public string GalleryDownloadUrl { get; set; } = "https://github.com/hosseinnarimanirad/Maptor/releases/latest/download/MaptorGallery-win-x64.zip";
    public string ReleasesUrl { get; set; } = "https://github.com/hosseinnarimanirad/Maptor/releases/latest";
    public string DefaultCulture { get; set; } = "en";
    /// <summary>Bound from configuration; left empty here because the binder appends to defaults instead of replacing them.</summary>
    public string[] Cultures { get; set; } = [];

    /// <summary>
    /// The samples shown on the home page, in this order: the folder names of gallery samples ("Snapping",
    /// "DayNight"). Bound from configuration and empty here, for the same reason as <see cref="Cultures"/>.
    /// </summary>
    public string[] FeaturedSamples { get; set; } = [];

    /// <summary>
    /// The links of the header, in this order. Text is a key of Resources/Site.resx; Href is a path under the culture
    /// ("samples") or an absolute address. Bound from configuration and empty here, for the same reason as
    /// <see cref="Cultures"/>.
    /// </summary>
    public SiteNavLink[] Nav { get; set; } = [];

    /// <summary>Slug of the gallery sample whose screenshot stands beside the home page's headline.</summary>
    public string HeroSample { get; set; } = "samples/wpf.gallery/samples/satelliteposition";

    /// <summary>The videos of the home page's player, in this order. Bound from configuration, empty here.</summary>
    public HomeVideo[] HomeVideos { get; set; } = [];

    /// <summary>The feature tiles of the home page, in this order. Bound from configuration, empty here.</summary>
    public HomeFeature[] HomeFeatures { get; set; } = [];

    public void Normalise()
    {
        Cultures = Cultures.Select(c => c.ToLowerInvariant()).Distinct().ToArray();
        if (Cultures.Length == 0) Cultures = [DefaultCulture];
        DefaultCulture = DefaultCulture.ToLowerInvariant();
    }

    public bool IsSupported(string? culture) =>
        culture is not null && Cultures.Contains(culture, StringComparer.OrdinalIgnoreCase);
}
