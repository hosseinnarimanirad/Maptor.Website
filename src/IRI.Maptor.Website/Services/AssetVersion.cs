using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace IRI.Maptor.Website.Services;

/// <summary>
/// Gives a file under wwwroot an address that changes when the file does ("/css/maptor.css?v=3f9a1c2e"), so a
/// browser or a CDN never shows a new page with the stylesheet it kept from before. Without it a page that
/// uses a new style rule is drawn without that rule until the visitor forces a reload.
/// </summary>
public sealed class AssetVersion(IWebHostEnvironment env)
{
    private readonly ConcurrentDictionary<string, string> _urls = new();

    /// <summary>The address of a site-absolute path such as "/css/maptor.css", with the file's fingerprint.</summary>
    public string Url(string path) => _urls.GetOrAdd(path, p =>
    {
        var root = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        var file = Path.Combine(root, p.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(file))
            return p;

        using var stream = File.OpenRead(file);

        return $"{p}?v={Convert.ToHexString(SHA256.HashData(stream), 0, 4).ToLowerInvariant()}";
    });
}
