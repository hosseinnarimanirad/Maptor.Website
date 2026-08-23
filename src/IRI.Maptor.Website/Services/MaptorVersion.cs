namespace IRI.Maptor.Website.Services;

/// <summary>
/// The library version this site documents, written by the ingest tool into maptor.version
/// (first line: tag or short commit; second line: full commit; third line: UTC timestamp).
/// </summary>
public sealed class MaptorVersion
{
    public string Label { get; }
    public string Commit { get; }
    public string IngestedAtUtc { get; }

    public MaptorVersion(IWebHostEnvironment env)
    {
        var candidates = new[]
        {
            Path.Combine(env.ContentRootPath, "maptor.version"),                   // published next to the app
            Path.Combine(AppContext.BaseDirectory, "maptor.version"),              // build output (linked item)
            Path.Combine(env.ContentRootPath, "..", "..", "maptor.version"),       // repository root during development
        };
        var path = candidates.FirstOrDefault(File.Exists);

        if (path is not null)
        {
            var lines = File.ReadAllLines(path);
            Label = lines.ElementAtOrDefault(0)?.Trim() ?? "dev";
            Commit = lines.ElementAtOrDefault(1)?.Trim() ?? string.Empty;
            IngestedAtUtc = lines.ElementAtOrDefault(2)?.Trim() ?? string.Empty;
        }
        else
        {
            Label = "dev"; Commit = string.Empty; IngestedAtUtc = string.Empty;
        }
    }
}
