using System.Text;
using System.Xml;

namespace IRI.Maptor.Website.Services;

/// <summary>Writes sitemap.xml (every page in every culture, with its language alternates) and robots.txt.</summary>
public sealed class SitemapWriter(ContentService content, SiteOptions options)
{
    private static readonly string[] Pages = ["", "features", "getting-started", "samples", "packages", "docs"];

    public string Sitemap(string baseUrl)
    {
        var paths = Pages.Concat(content.Index.Select(e => "docs/" + e.Slug)).Distinct().ToList();

        var sb = new StringBuilder();
        using (var xml = XmlWriter.Create(sb, new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8 }))
        {
            const string sm = "http://www.sitemaps.org/schemas/sitemap/0.9";
            const string xhtml = "http://www.w3.org/1999/xhtml";

            xml.WriteStartElement("urlset", sm);
            xml.WriteAttributeString("xmlns", "xhtml", null, xhtml);

            foreach (var path in paths)
            foreach (var culture in options.Cultures)
            {
                xml.WriteStartElement("url", sm);
                xml.WriteElementString("loc", sm, Url(baseUrl, culture, path));

                foreach (var other in options.Cultures)
                {
                    xml.WriteStartElement("xhtml", "link", xhtml);
                    xml.WriteAttributeString("rel", "alternate");
                    xml.WriteAttributeString("hreflang", other);
                    xml.WriteAttributeString("href", Url(baseUrl, other, path));
                    xml.WriteEndElement();
                }

                xml.WriteEndElement();
            }

            xml.WriteEndElement();
        }

        // StringBuilder output says utf-16; the response is UTF-8
        return sb.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"");
    }

    public static string Robots(string baseUrl) => $"User-agent: *\nAllow: /\nSitemap: {baseUrl.TrimEnd('/')}/sitemap.xml\n";

    private static string Url(string baseUrl, string culture, string path) => $"{baseUrl.TrimEnd('/')}/{culture}/{path}";
}
