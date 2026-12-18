namespace IRI.Maptor.Website.Components.Pages;

public partial class Home
{
    /// <summary>The code of the home page's "few lines of C#" section (the same as on Getting started).</summary>
    private const string CodeSample = """
        using IRI.Maptor.Core.ShapefileFormat;
        using IRI.Maptor.Core.Spatial.Analysis;

        var features = Shapefile.ReadAsFeature("roads.shp");

        foreach (var feature in features)
        {
            var length = SpatialUtility.GetSphericalLength(
                feature.TheGeometry);
            Console.WriteLine($"{feature.Id}: {length:N0} m");
        }
        """;
}
