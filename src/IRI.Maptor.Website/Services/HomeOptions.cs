namespace IRI.Maptor.Website.Services;

/// <summary>One video of the home page's player: the doc page whose video it plays, and its texts.</summary>
public sealed class HomeVideo
{
    /// <summary>Resource keys are Home.Video.{Key}.Title and .Text.</summary>
    public string Key { get; set; } = "";

    /// <summary>Slug of the doc page that has the video ("samples/wpf.gallery/samples/snapping").</summary>
    public string Slug { get; set; } = "";
}

/// <summary>One feature tile of the home page.</summary>
public sealed class HomeFeature
{
    /// <summary>Resource keys are Home.Feature.{Key}.Title and .Text.</summary>
    public string Key { get; set; } = "";

    /// <summary>Slug of the doc page the tile opens.</summary>
    public string Slug { get; set; } = "";

    /// <summary>
    /// The picture: a site path ("/img/features/x.jpg") or the slug of a page with a screenshot.png. Without one the
    /// tile shows <see cref="Emblem"/> on a coloured panel.
    /// </summary>
    public string? Image { get; set; }

    /// <summary>Short text drawn in place of a picture ("SQL Server · PostGIS · SQLite").</summary>
    public string? Emblem { get; set; }
}
