using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Caller-selected path-factory adapters for 0.8.0 contour tracing.</summary>
public static partial class ContourTracing
{
    public static IReadOnlyList<TPath> TracePathsFromIntercepts<TPath, TPoint>(IColumnSampledContour contour,
        double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(TracePathsFromIntercepts<TPoint>(contour, accuracy));

    public static IReadOnlyList<TPath> TracePathsFromSamples<TPath, TPoint>(ISampledContour contour,
        double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(TracePathsFromSamples<TPoint>(contour, accuracy));

    public static IReadOnlyList<TPath> TracePathsFromDistanceField<TPath, TPoint>(
        ISampledSignedDistanceField<ISampledContour> distanceField, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(TracePathsFromDistanceField<TPoint>(distanceField, accuracy));

    private static IReadOnlyList<TPath> Convert<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> paths)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => paths.Select(path => TPath.FromPath(path)).ToArray();
}
