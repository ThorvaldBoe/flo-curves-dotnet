using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Caller-selected path-factory adapters for 0.8.0 brush-stroke tracing.</summary>
public static partial class BrushStrokeSampling
{
    public static IReadOnlyList<TPath> TracePathsFromCurve<TPath, TCurve, TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierCurve<TCurve, TPoint> curve, double step, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPathPoint>
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TPathPoint : struct, IVectorCoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<ISampledContour>
        => Convert<TPath, TPathPoint>(TracePathsFromCurve<TCurve, TPoint, TPathPoint, TDaub>(brush, curve, step, accuracy));

    public static IReadOnlyList<TPath> TracePathsFromCurve<TPath, TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, Curve<TPoint> curve, double step, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPathPoint>
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TPathPoint : struct, IVectorCoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<ISampledContour>
        => Convert<TPath, TPathPoint>(TracePathsFromCurve<TPoint, TPathPoint, TDaub>(brush, curve, step, accuracy));

    public static IReadOnlyList<TPath> TracePathsFromPath<TPath, TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPathPoint>
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TPathPoint : struct, IVectorCoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<ISampledContour>
        => Convert<TPath, TPathPoint>(TracePathsFromPath<TPoint, TPathPoint, TDaub>(brush, path, step, accuracy));

    public static IReadOnlyList<TPath> TracePathsFromPathUsingIntercepts<TPath, TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPathPoint>
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TPathPoint : struct, IVectorCoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
        => Convert<TPath, TPathPoint>(TracePathsFromPathUsingIntercepts<TPoint, TPathPoint, TDaub>(brush, path, step, accuracy));

    private static IReadOnlyList<TPath> Convert<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> paths)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => paths.Select(path => TPath.FromPath(path)).ToArray();
}
