namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A raster that provides signed distances and the contour used to derive its boundary.</summary>
public interface ISampledSignedDistanceField<out TContour> where TContour : ISampledContour
{
    ContourSize FieldSize { get; }
    double DistanceAtPoint(ContourPosition position);
    TContour AsContour { get; }
}
