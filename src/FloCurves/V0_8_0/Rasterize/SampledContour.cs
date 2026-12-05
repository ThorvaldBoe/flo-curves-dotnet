using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>The dimensions of a sampled contour, in pixels.</summary>
public readonly record struct ContourSize(int Width, int Height);

/// <summary>An integer sample coordinate, with y increasing down the contour.</summary>
public readonly record struct ContourPosition(int X, int Y);

/// <summary>A shape represented by ordered horizontal spans at each y sample.</summary>
public interface ISampledContour
{
    ContourSize Size { get; }
    IReadOnlyList<Interval1D> InterceptsOnLine(double y);
    IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y);
}
