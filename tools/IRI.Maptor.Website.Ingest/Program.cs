// Maptor website ingest tool.
//
// Reads the Maptor repository (a local clone) and produces the site's generated content:
//   Content/en/docs/**.md          one page per README under src/{Core,Infrastructure,Presentation} and samples/
//   Content/index.json             navigation index (slug, title, kind, tier, nuget id, summary)
//   wwwroot/content/<slug>/...     images referenced by those READMEs
//   maptor.version                 label + commit + timestamp of the ingested repository
//
// Usage:
//   dotnet run --project tools/IRI.Maptor.Website.Ingest -- --repo ..\IRI.Japey
//   dotnet run --project tools/IRI.Maptor.Website.Ingest -- --repo ..\Maptor --site src\IRI.Maptor.Website --label v2.11.0
//
// The README files are the single source of truth; nothing here is meant to be hand-edited.

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

var options = IngestOptions.Parse(args);
if (options is null) return 1;

var ingest = new Ingest(options);
return ingest.Run();

sealed record IngestOptions(string RepoPath, string SitePath, string? Label)
{
    public static IngestOptions? Parse(string[] args)
    {
        string? repo = null, site = null, label = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--repo": repo = args[++i]; break;
                case "--site": site = args[++i]; break;
                case "--label": label = args[++i]; break;
                case "-h" or "--help": Usage(); return null;
            }
        }

        if (repo is null)
        {
            Usage();
            return null;
        }

        // default site path: the website project relative to this tool's source folder
        site ??= Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "IRI.Maptor.Website"));

        repo = Path.GetFullPath(repo);
        site = Path.GetFullPath(site);

        if (!Directory.Exists(Path.Combine(repo, "src", "Core")))
        {
            Console.Error.WriteLine($"'{repo}' does not look like the Maptor repository (no src/Core).");
            return null;
        }

        if (!File.Exists(Path.Combine(site, "IRI.Maptor.Website.csproj")))
        {
            Console.Error.WriteLine($"'{site}' does not contain IRI.Maptor.Website.csproj; pass --site.");
            return null;
        }

        return new IngestOptions(repo, site, label);
    }

    static void Usage() => Console.Error.WriteLine(
        "usage: IRI.Maptor.Website.Ingest --repo <path-to-Maptor-clone> [--site <path-to-IRI.Maptor.Website>] [--label <version-label>]");
}

sealed record Doc(string RepoDir, string Slug, string Kind, string? Tier, string Title, string? Summary, string? NuGetId, string Body);

sealed class Ingest(IngestOptions o)
{
    const string GitHub = "https://github.com/hosseinnarimanirad/Maptor";
    static readonly string[] Roots = ["src/Core", "src/Infrastructure", "src/Presentation", "samples"];
    static readonly string[] SkipFragments = ["/bin/", "/obj/", "/ThirdPartyLibraries/", "/node_modules/", "/.claude/", "/IRI.Maptor.Tag.", "/IRI.Maptor.MasterProjectWPF/", "/IRI.Maptor.SampleMauiApp/"];

    readonly string _docsOut = Path.Combine(o.SitePath, "Content", "en", "docs");
    readonly string _assetsOut = Path.Combine(o.SitePath, "wwwroot", "content");
    readonly Dictionary<string, string> _slugByDir = new(StringComparer.OrdinalIgnoreCase);   // repo-relative dir -> slug
    int _assetsCopied;

    public int Run()
    {
        var readmes = Roots
            .Select(r => Path.Combine(o.RepoPath, r))
            .Where(Directory.Exists)
            .SelectMany(r => Directory.EnumerateFiles(r, "README.md", SearchOption.AllDirectories))
            .Select(Rel)
            .Where(p => !SkipFragments.Any(s => ("/" + p).Contains(s, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();

        foreach (var readme in readmes)
        {
            var dir = Path.GetDirectoryName(readme)!.Replace('\\', '/');
            _slugByDir[dir] = SlugFor(dir);
        }

        ResetDir(_docsOut);
        ResetDir(_assetsOut);

        var docs = new List<Doc>();

        foreach (var readme in readmes)
        {
            var doc = Build(readme);
            docs.Add(doc);

            var outPath = Path.Combine(_docsOut, doc.Slug.Replace('/', Path.DirectorySeparatorChar) + ".md");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
            File.WriteAllText(outPath, FrontMatter(doc) + doc.Body, new UTF8Encoding(false));
        }

        var index = docs.Select(d => new { slug = d.Slug, title = d.Title, kind = d.Kind, tier = d.Tier, nuGetId = d.NuGetId, sourcePath = d.RepoDir, summary = d.Summary });
        File.WriteAllText(Path.Combine(o.SitePath, "Content", "index.json"),
            JsonSerializer.Serialize(index, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
            new UTF8Encoding(false));

        WriteVersion();

        Console.WriteLine($"{docs.Count} pages, {_assetsCopied} assets -> {o.SitePath}");
        foreach (var g in docs.GroupBy(d => d.Kind).OrderBy(g => g.Key))
            Console.WriteLine($"  {g.Key,-8} {g.Count()}");

        return 0;
    }

    // ------------------------------------------------------------------ one README -> one Doc

    Doc Build(string readmeRel)
    {
        var dir = Path.GetDirectoryName(readmeRel)!.Replace('\\', '/');
        var slug = _slugByDir[dir];
        var text = File.ReadAllText(Path.Combine(o.RepoPath, readmeRel)).Replace("\r\n", "\n");

        var segments = slug.Split('/');
        var tier = segments[0];
        var kind = tier == "samples" ? "sample"
                 : segments.Length == 1 ? "tier"
                 : segments.Length == 2 ? "package"
                 : "topic";

        var folderName = dir.Split('/').Last();
        string? nuget = null;
        if (kind == "package")
        {
            var m = Regex.Match(text, @"nuget\.org/packages/(IRI\.Maptor\.[A-Za-z0-9.]+?)/?[)\s""']");
            if (m.Success && m.Groups[1].Value.Equals(folderName, StringComparison.OrdinalIgnoreCase))
                nuget = m.Groups[1].Value;
            else if (Regex.IsMatch(text, @"img\.shields\.io/nuget/v/" + Regex.Escape(folderName)))
                nuget = folderName;
        }

        var title = Regex.Match(text, @"^#\s+(.+)$", RegexOptions.Multiline) is { Success: true } h ? h.Groups[1].Value.Trim() : folderName;
        var summary = Summary(text);
        var body = RewriteLinks(text, dir, slug);

        return new Doc(dir, slug, kind, tier, title, summary, nuget, body);
    }

    /// <summary>src/Core/IRI.Maptor.Core.Graph/Search -> core/graph/search; samples/IRI.Maptor.Samples.Wpf.Gallery/Samples/GoTo -> samples/wpf.gallery/samples/goto</summary>
    static string SlugFor(string repoDir)
    {
        var parts = repoDir.Split('/').ToList();
        if (parts[0] == "src") parts.RemoveAt(0);

        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            if (p.StartsWith("IRI.Maptor.Samples.", StringComparison.OrdinalIgnoreCase)) p = p["IRI.Maptor.Samples.".Length..];
            else if (p.StartsWith("IRI.Maptor.", StringComparison.OrdinalIgnoreCase))
            {
                p = p["IRI.Maptor.".Length..];
                // drop the tier prefix on package folders: Core.Graph -> Graph
                if (i > 0 && p.Contains('.') && p.StartsWith(parts[0].Replace("IRI.Maptor.", "") + ".", StringComparison.OrdinalIgnoreCase))
                    p = p[(p.IndexOf('.') + 1)..];
            }
            parts[i] = p.ToLowerInvariant();
        }

        return string.Join('/', parts);
    }

    /// <summary>First paragraph after the H1 that reads like prose (at least 60 characters once markdown is stripped).</summary>
    static string? Summary(string text)
    {
        var paragraphs = new List<string>();
        var current = new StringBuilder();
        bool afterH1 = false;

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (!afterH1) { afterH1 = line.StartsWith("# "); continue; }

            bool isProse = line.Length > 0 && !(line.StartsWith('#') || line.StartsWith('|') || line.StartsWith('<') || line.StartsWith("```") || line.StartsWith("- ") || line.StartsWith("* ") || line.StartsWith("---"));

            if (isProse) { current.Append(current.Length > 0 ? " " : "").Append(line); continue; }
            if (current.Length > 0) { paragraphs.Add(current.ToString()); current.Clear(); }
            if (line.StartsWith("```") || line.StartsWith('|')) break;        // stop at the first code block or table
        }
        if (current.Length > 0) paragraphs.Add(current.ToString());

        var cleaned = paragraphs.Select(Clean).Where(p => p.Length > 0).ToList();
        var pick = cleaned.FirstOrDefault(p => p.Length >= 60) ?? cleaned.FirstOrDefault();
        if (pick is null) return null;

        return pick.Length > 220 ? pick[..217].TrimEnd() + "…" : pick;
    }

    static string Clean(string s)
    {
        s = Regex.Replace(s, @"!\[[^\]]*\]\([^)]*\)", "");          // images
        s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1");       // links -> text
        s = Regex.Replace(s, @"\[\]\([^)]*\)", "");               // links whose text was an image (badges)
        s = Regex.Replace(s, @"<[^>]+>", "");                       // inline html
        s = Regex.Replace(s, @"[`*_]", "");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    static string FrontMatter(Doc d)
    {
        var sb = new StringBuilder("---\n");
        sb.Append("title: ").Append(d.Title.Replace("\n", " ")).Append('\n');
        sb.Append("kind: ").Append(d.Kind).Append('\n');
        if (d.Tier is not null) sb.Append("tier: ").Append(d.Tier).Append('\n');
        if (d.NuGetId is not null) sb.Append("nuget: ").Append(d.NuGetId).Append('\n');
        sb.Append("source: ").Append(d.RepoDir).Append('\n');
        if (d.Summary is not null) sb.Append("description: ").Append(d.Summary.Replace("\n", " ")).Append('\n');
        sb.Append("---\n\n");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ links

    // the link text may hold escaped brackets, as in [\[MS-SSCLRT\]](./OfficialDoc.md): such a link used to be
    // left as it was, a relative address that is a dead page on the site
    static readonly Regex MdLink = new(@"(!?)\[((?:\\.|[^\]\\])*)\]\(([^)\s]+)(\s+""[^""]*"")?\)", RegexOptions.Compiled);
    static readonly Regex HtmlSrc = new(@"(<(?:img|a)\b[^>]*?\b(?:src|href)=)([""'])([^""']+)\2", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    string RewriteLinks(string text, string readmeDir, string slug)
    {
        text = MdLink.Replace(text, m =>
        {
            var isImage = m.Groups[1].Value == "!";
            var target = Resolve(m.Groups[3].Value, readmeDir, slug, isImage);
            return $"{m.Groups[1].Value}[{m.Groups[2].Value}]({target}{m.Groups[4].Value})";
        });

        text = HtmlSrc.Replace(text, m =>
        {
            var isImage = m.Groups[1].Value.StartsWith("<img", StringComparison.OrdinalIgnoreCase);
            var target = Resolve(m.Groups[3].Value, readmeDir, slug, isImage);
            return $"{m.Groups[1].Value}{m.Groups[2].Value}{target}{m.Groups[2].Value}";
        });

        return text;
    }

    /// <summary>Maps a link target found in a README to where that thing lives on the site (or on GitHub).</summary>
    string Resolve(string target, string readmeDir, string slug, bool isImage)
    {
        if (target.StartsWith('#') || target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) return target;

        string path, suffix = "";
        var hash = target.IndexOfAny(['#', '?']);
        if (hash >= 0) { suffix = target[hash..]; target = target[..hash]; }

        var gh = Regex.Match(target, @"^https?://github\.com/hosseinnarimanirad/Maptor/(?:blob|tree)/[^/]+/(.+)$", RegexOptions.IgnoreCase);
        var ghRaw = Regex.Match(target, @"^https?://raw\.githubusercontent\.com/hosseinnarimanirad/Maptor/[^/]+/(.+)$", RegexOptions.IgnoreCase);

        if (gh.Success) path = gh.Groups[1].Value;
        else if (ghRaw.Success) path = ghRaw.Groups[1].Value;
        else if (Regex.IsMatch(target, @"^[a-z][a-z0-9+.-]*:", RegexOptions.IgnoreCase) || target.StartsWith("//")) return target + suffix;   // external
        else if (target.StartsWith('/')) return target + suffix;                                                                             // already site-absolute
        else path = Normalize(readmeDir + "/" + Uri.UnescapeDataString(target));

        path = path.Replace('\\', '/').TrimEnd('/');

        // repository root README -> site home
        if (path.Equals("README.md", StringComparison.OrdinalIgnoreCase)) return "/" + suffix;

        // another ingested README (or its folder) -> site page
        var dirOfTarget = path.EndsWith("/README.md", StringComparison.OrdinalIgnoreCase) ? path[..^"/README.md".Length] : path;
        if (_slugByDir.TryGetValue(dirOfTarget, out var targetSlug)) return "/docs/" + targetSlug + suffix;

        // a file inside the repository
        var full = Path.Combine(o.RepoPath, path.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(full))
        {
            if (isImage || IsAsset(path))
            {
                var file = Path.GetFileName(path);
                var dest = Path.Combine(_assetsOut, slug.Replace('/', Path.DirectorySeparatorChar), file);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                if (!File.Exists(dest)) { File.Copy(full, dest); _assetsCopied++; }
                return $"/content/{slug}/{Uri.EscapeDataString(file)}" + suffix;
            }

            return $"{GitHub}/blob/master/{path}" + suffix;
        }

        if (Directory.Exists(full)) return $"{GitHub}/tree/master/{path}" + suffix;

        // unknown: keep whatever it was, but make it absolute on GitHub so it is at least not a dead relative link
        return $"{GitHub}/blob/master/{path}" + suffix;
    }

    static bool IsAsset(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".gif" or ".svg" or ".webp" or ".pdf";

    static string Normalize(string path)
    {
        var parts = new List<string>();
        foreach (var p in path.Replace('\\', '/').Split('/'))
        {
            if (p == "." || p.Length == 0) continue;
            if (p == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); continue; }
            parts.Add(p);
        }
        return string.Join('/', parts);
    }

    // ------------------------------------------------------------------ misc

    string Rel(string full) => Path.GetRelativePath(o.RepoPath, full).Replace('\\', '/');

    static void ResetDir(string dir)
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        Directory.CreateDirectory(dir);
    }

    void WriteVersion()
    {
        // label: explicit --label, else the tag on HEAD, else "<branch>@<short sha>" (an old unrelated tag would be misleading)
        var label = o.Label
                    ?? Git("describe --tags --exact-match")
                    ?? ((Git("rev-parse --abbrev-ref HEAD") ?? "detached") + "@" + (Git("rev-parse --short HEAD") ?? "unknown"));
        var commit = Git("rev-parse HEAD") ?? "";
        File.WriteAllText(Path.Combine(o.SitePath, "..", "..", "maptor.version"),
            $"{label}\n{commit}\n{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}\n", new UTF8Encoding(false));
        Console.WriteLine($"maptor.version: {label} {commit[..Math.Min(7, commit.Length)]}");
    }

    string? Git(string args)
    {
        try
        {
            var psi = new ProcessStartInfo("git", $"-C \"{o.RepoPath}\" {args}") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            using var p = Process.Start(psi)!;
            var output = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit();
            return p.ExitCode == 0 && output.Length > 0 ? output : null;
        }
        catch
        {
            return null;
        }
    }
}
