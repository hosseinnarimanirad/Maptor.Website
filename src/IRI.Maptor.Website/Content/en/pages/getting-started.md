---
title: Getting started
description: Install a Maptor package, read a shapefile, and put a map in a WPF window.
kind: page
---

# Getting started

Maptor is published as a set of NuGet packages named `IRI.Maptor.*`. Pick the tier you need:
the UI-free core for geometry and formats, the infrastructure adapters for databases, or the WPF
map control.

## 1. Install a package

```bash
# core spatial engine: geometry model, analysis, format I/O
dotnet add package IRI.Maptor.Core.Spatial

# Shapefile read/write
dotnet add package IRI.Maptor.Core.ShapefileFormat

# WPF map viewer and UI controls (net8.0-windows)
dotnet add package IRI.Maptor.Presentation.Wpf
```

The full list, with the README of each library, is on the [Packages](../packages) page.

## 2. Read a shapefile and measure something

```csharp
using IRI.Maptor.Core.ShapefileFormat;
using IRI.Maptor.Core.Spatial.Analysis;

var features = Shapefile.ReadAsFeature("roads.shp");

foreach (var feature in features)
{
    var length = SpatialUtility.GetSphericalLength(feature.TheGeometry);
    Console.WriteLine($"{feature.Id}: {length:N0} m");
}
```

## 3. Put a map in a WPF window

The smallest complete application is the [Hello map](docs/samples/wpf.hellomap) sample — an
`App.xaml` that merges the Maptor resource dictionaries, a `MapViewer` in a window, and four
lines of initialization:

```csharp
var presenter = new HelloMapViewModel();                       // MapViewModelBase subclass

presenter.InitializeSettings(ProxySettings.Default, BaseMapSettings.Default,
    new MapSettings { InitialExtent = BoundingBoxes.WebMercator_Europe }, GeneralSettings.Default);

await MapInitializationHelper.InitializeMapAsync(map, this, presenter);

DataContext = presenter;
presenter.SelectedMapProvider = TileMapProviderFactory.GoogleRoadMap;
```

From there, the [WPF gallery](docs/samples/wpf.gallery) adds one feature per page: legend,
go-to dialog, identify, drawing, markers, measurement, localization.

To see every page without building anything, [download the gallery for Windows](https://github.com/hosseinnarimanirad/Maptor/releases/latest/download/MaptorGallery-win-x64.zip).

## 4. Web and mobile

The same core libraries run in web and mobile apps. The repository also has a Blazor map component and a
.NET MAUI map; they are used from source for now. See the [presentation tier](docs/presentation).

## 5. Build from source

```bash
git clone https://github.com/hosseinnarimanirad/Maptor.git
cd Maptor
dotnet build
```

Requires the .NET 8 SDK; the WPF projects need Windows.

## Where next

- [Packages](../packages) — every library with its README.
- [Samples](../samples) — runnable programs, one folder each.
- [GitHub](https://github.com/hosseinnarimanirad/Maptor) — source, issues, releases.
