<#
.SYNOPSIS
    Builds the Maptor website from the PUBLIC repository and produces an IIS-ready folder.

.DESCRIPTION
    The website is always built from the public repository, never the private one, because the
    private repository contains material that is not published and may not be available on the
    machine that builds the site.

    Steps:
      1. verify the public clone is present and note the version it is pinned to
      2. ingest READMEs, samples and screenshots from it into Content/en/docs + wwwroot/content
      3. dotnet publish the site
      4. leave a ready-to-copy folder for the IIS deployment described in deploy/iis.md

    This script never commits or pushes anything.

.PARAMETER PublicRepo
    Path to the public Maptor clone. Default: ..\IRI.Japey\external\Maptor relative to this repository.

.PARAMETER Label
    Version label shown in the site footer, e.g. v2.12.0. Defaults to the tag on the public
    repository's HEAD, or <branch>@<short-sha> when HEAD is not tagged.

.PARAMETER OutputPath
    Where to publish. Default: .\publish

.EXAMPLE
    .\build\sync-and-publish.ps1
    .\build\sync-and-publish.ps1 -PublicRepo ..\IRI.Japey\external\Maptor -Label v2.12.0
#>
[CmdletBinding()]
param(
    [string] $PublicRepo = '..\IRI.Japey\external\Maptor',
    [string] $Label,
    [string] $OutputPath = 'publish',
    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$Root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Site = Join-Path $Root 'src\IRI.Maptor.Website'
$Ingest = Join-Path $Root 'tools\IRI.Maptor.Website.Ingest'

Push-Location $Root
try {
    if (-not (Test-Path $PublicRepo)) { throw "Public repository not found at '$PublicRepo'." }
    $Public = (Resolve-Path $PublicRepo).Path

    if ($Public -eq $Root) { throw 'PublicRepo must not be the website repository.' }
    if (-not (Test-Path (Join-Path $Public 'src\Core'))) {
        throw "'$Public' does not look like the Maptor repository."
    }

    Write-Host "public repo : $Public" -ForegroundColor Cyan
    Write-Host "output      : $OutputPath" -ForegroundColor Cyan

    # A dirty public clone means the site would document content that is not committed anywhere.
    $dirty = & git -C $Public status --porcelain
    if ($dirty) {
        Write-Host ''
        Write-Host "WARNING: the public repository has $((($dirty) | Measure-Object).Count) uncommitted change(s)." -ForegroundColor Yellow
        Write-Host '         The site will be built from that working tree; the version label below' -ForegroundColor Yellow
        Write-Host '         refers to the last commit, so it will understate what is published.' -ForegroundColor Yellow
        Write-Host ''
    }

    # ---------------------------------------------------------------- 1. ingest
    Write-Host '== Ingesting content ==' -ForegroundColor Cyan

    $ingestArgs = @('--repo', $Public, '--site', $Site)
    if ($Label) { $ingestArgs += @('--label', $Label) }

    & dotnet run --project $Ingest -c $Configuration -- @ingestArgs
    if ($LASTEXITCODE -ne 0) { throw 'Ingest failed.' }

    $versionFile = Join-Path $Root 'maptor.version'
    if (Test-Path $versionFile) {
        Write-Host ("pinned to  : {0}" -f ((Get-Content $versionFile)[0])) -ForegroundColor Green
    }

    # ---------------------------------------------------------------- 2. publish
    Write-Host ''
    Write-Host '== Publishing the site ==' -ForegroundColor Cyan

    if (Test-Path $OutputPath) { Remove-Item $OutputPath -Recurse -Force }

    & dotnet publish $Site -c $Configuration -o $OutputPath --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

    # ---------------------------------------------------------------- 3. sanity checks
    Write-Host ''
    Write-Host '== Verifying the published output ==' -ForegroundColor Cyan

    $required = @('web.config', 'IRI.Maptor.Website.dll', 'maptor.version', 'Content', 'wwwroot')
    $missing = $required | Where-Object { -not (Test-Path (Join-Path $OutputPath $_)) }
    if ($missing) { throw ("Publish output is incomplete; missing: {0}" -f ($missing -join ', ')) }

    $docCount = (Get-ChildItem (Join-Path $OutputPath 'Content\en\docs') -Recurse -Filter *.md -ErrorAction SilentlyContinue).Count
    $assetCount = (Get-ChildItem (Join-Path $OutputPath 'wwwroot\content') -Recurse -File -ErrorAction SilentlyContinue).Count
    Write-Host ("{0} generated doc pages, {1} content assets" -f $docCount, $assetCount) -ForegroundColor Green
    if ($docCount -lt 20) { throw "Only $docCount doc pages were produced; the ingest looks wrong." }

    Write-Host 'web.config, content and assets present  OK' -ForegroundColor Green

    # ---------------------------------------------------------------- 4. hand off
    $full = (Resolve-Path $OutputPath).Path
    Write-Host ''
    Write-Host '== Done ==' -ForegroundColor Cyan
    Write-Host "Ready to deploy: $full"
    Write-Host ''
    Write-Host 'On the IIS server (see deploy/iis.md):'
    Write-Host '  1. drop app_offline.htm into the site folder'
    Write-Host "  2. copy the contents of '$full' over it"
    Write-Host '  3. remove app_offline.htm'
}
finally {
    Pop-Location
}
