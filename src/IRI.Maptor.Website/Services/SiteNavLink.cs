namespace IRI.Maptor.Website.Services;

/// <summary>One header link, read from configuration (see <see cref="SiteOptions.Nav"/>).</summary>
public sealed class SiteNavLink
{
    /// <summary>Key of the link text in Resources/Site.resx.</summary>
    public string Text { get; set; } = "";

    /// <summary>A path under the culture ("samples") or an absolute address.</summary>
    public string Href { get; set; } = "";

    public bool IsExternal => Href.StartsWith("http", StringComparison.OrdinalIgnoreCase);
}
