# Maptor website

The public website for the [Maptor](https://github.com/hosseinnarimanirad/Maptor) spatial
framework: landing page, getting-started guide, one page per library (generated from each
project's README), and the samples gallery. English and Persian (right-to-left).

ASP.NET Core 8 Blazor Web App rendered server-side (static SSR, no WebAssembly, no SignalR);
Markdown is rendered once at startup with Markdig and served as plain HTML.

## Layout

| Path | What |
|---|---|
| `src/IRI.Maptor.Website/` | the web app |
| `src/IRI.Maptor.Website/Content/{en,fa}/pages/` | hand-written pages (getting started); a missing `fa` page falls back to `en` with a notice |
| `src/IRI.Maptor.Website/Content/en/docs/` | **generated** from the Maptor repository — never edit by hand |
| `src/IRI.Maptor.Website/Resources/Site*.resx` | UI strings (`Site.resx` English, `Site.fa.resx` Persian) |
| `src/IRI.Maptor.Website/wwwroot/css/maptor.css` | theme; tokens come from `brand/design-system` in the Maptor repo |
| `tools/IRI.Maptor.Website.Ingest/` | the ingest tool that produces the generated content |
| `maptor.version` | **generated**: which Maptor commit the site documents (shown in the footer) |

Generated paths are git-ignored; the site is complete only after running the ingest tool.

## Run locally

```powershell
# 1. pull docs, samples and screenshots from a Maptor clone (sibling folder by default)
dotnet run --project tools/IRI.Maptor.Website.Ingest -- --repo ..\IRI.Japey\external\Maptor

# 2. run the site
dotnet run --project src/IRI.Maptor.Website
```

Open <http://localhost:5090/>. `/` redirects to `/en/` or `/fa/` from the browser language; the
header switch remembers the choice in a cookie.

## Building a release

```powershell
.\build\sync-and-publish.ps1 -PublicRepo ..\IRI.Japey\external\Maptor -Label v2.12.0
```

Ingests from the public repository, publishes, verifies the output and leaves an IIS-ready
folder in `publish\`. See [deploy/iis.md](deploy/iis.md) for the server steps.

**The site is always built from the PUBLIC repository**, never the private monorepo: the private
repository contains material that is deliberately not published and may not exist on the machine
that builds the site. The private repository reaches the public one through
`build\publish-public.ps1` in the private repo — a one-way mirror, private to public only.

## How content stays in sync with the library

- Technical documentation is written **only** in the Maptor repository (READMEs under `src/` and
  `samples/`). The ingest tool copies them into `Content/en/docs/`, rewrites links (another README
  → its page here, a source file → GitHub, an image → `wwwroot/content/`), and writes
  `maptor.version` with the commit it read.
- Run the tool whenever the library's `master` changes or a release is tagged; pass
  `--label v2.12.0` so the footer shows the release rather than a commit hash. The CI workflow of
  the public repository will do this on push to `master` / on release and publish the result.
- **Videos.** Videos are not kept in the Maptor repository. Drop the file into the description of its
  `media` release on GitHub (or into any comment box): GitHub gives it an address of the form
  `https://github.com/user-attachments/assets/<id>`. Put that address alone on a line of the README. GitHub
  shows a player there, and so does the site (its still picture is a frame of the video); the sample's
  card gets a "video" mark. A line that is nothing but a link to an `.mp4` or `.webm` file, as in
  `[Watch the video](clip.mp4)`, becomes a player on the site too.
  The site serves its own copy: the ingest tool keeps the files in `media-cache/` (git-ignored, beside this
  README) and downloads each one there the first time.
- Persian translations of hand-written pages live in `Content/fa/pages/`. Library docs are served
  in English under the Persian UI until a translation exists.

## URL scheme

| URL | Page |
|---|---|
| `/{culture}/` | home |
| `/{culture}/getting-started` | `Content/{culture}/pages/getting-started.md` |
| `/{culture}/packages` | package index grouped by tier |
| `/{culture}/samples` | samples gallery |
| `/{culture}/docs/{slug}` | an ingested README; slug = repo path with `IRI.Maptor.` prefixes removed, e.g. `core/graph/search`, `samples/wpf.gallery/samples/goto` |

## Deploy (Windows / IIS)

See [deploy/iis.md](deploy/iis.md).
