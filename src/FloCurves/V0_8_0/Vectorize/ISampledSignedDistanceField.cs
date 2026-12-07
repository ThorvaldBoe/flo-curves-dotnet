using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A sampled field that reports signed distance from each sample to its edge.</summary>
public interface ISampledSignedDistanceField
{
    ContourSize FieldSize { get; }
    double DistanceAtPoint(ContourPosition position);
}

/// <summary>A sampled signed distance field with a directly available contour representation.</summary>
public interface ISampledSignedDistanceField<out TContour> : ISampledSignedDistanceField
    where TContour : ISampledContour
{
    TContour AsContour { get; }
}