using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;
using V080BrushStroke = FloCurves.V0_8_0.Vectorize.BrushStrokeSampling;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>Samples 3D Bézier curves and paths as variable-radius 2D brush strokes.</summary>
public static class BrushStroke
{
    public static (IEnumerable<(TDaub Daub, ContourPosition Position)> Daubs, Coord2 Offset)
        DaubsFromCurve<TPoint, TDaub>(IDaubBrush<TDaub> brush, Curve<TPoint> curve, double step, double maxError)
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        ArgumentNullException.ThrowIfNull(brush);
        ArgumentNullException.ThrowIfNull(curve);
        var (daubs, offset) = V080BrushStroke.DaubsFromCurve(
            new BrushAdapter<TDaub>(brush), ToV080(curve), step, maxError);
        return (daubs.Select(item => (item.Daub.Source, new ContourPosition(item.Position.X, item.Position.Y))), offset);
    }

    public static (IEnumerable<(TDaub Daub, ContourPosition Position)> Daubs, Coord2 Offset)
        DaubsFromPath<TPoint, TDaub>(IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double maxError)
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        ArgumentNullException.ThrowIfNull(brush);
        ArgumentNullException.ThrowIfNull(path);
        var convertedPath = FloCurves.V0_8_0.Bezier.Path.BezierPath<TPoint>.FromPoints(
            path.StartPoint,
            path.GetSegments().Select(segment => new FloCurves.V0_8_0.Bezier.Path.PathSegment<TPoint>(
                segment.Control1, segment.Control2, segment.EndPoint)));
        var (daubs, offset) = V080BrushStroke.DaubsFromPath(
            new BrushAdapter<TDaub>(brush), convertedPath, step, maxError);
        return (daubs.Select(item => (item.Daub.Source, new ContourPosition(item.Position.X, item.Position.Y))), offset);
    }

    public static IReadOnlyList<BezierPath<TPathPoint>> FromCurve<TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, Curve<TPoint> curve, double step, double maxError)
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TPathPoint : struct, IVectorCoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        var (daubs, offset) = DaubsFromCurve(brush, curve, step, maxError);
        var field = DaubBrushDistanceField<TDaub>.FromDaubs(daubs);
        return Translate(ContourTracing.TracePathsFromDistanceField<TPathPoint>(field, maxError), offset);
    }

    public static IReadOnlyList<BezierPath<TPathPoint>> FromPath<TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double maxError)
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TPathPoint : struct, IVectorCoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        var (daubs, offset) = DaubsFromPath(brush, path, step, maxError);
        var field = DaubBrushDistanceField<TDaub>.FromDaubs(daubs);
        return Translate(ContourTracing.TracePathsFromDistanceField<TPathPoint>(field, maxError), offset);
    }

    public static IReadOnlyList<BezierPath<TPathPoint>> FromPathUsingIntercepts<TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double maxError)
        where TPoint : struct, IVectorCoordinate3D<TPoint>
        where TPathPoint : struct, IVectorCoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        var (daubs, offset) = DaubsFromPath(brush, path, step, maxError);
        var field = DaubBrushDistanceField<TDaub>.FromDaubs(daubs);
        return Translate(ContourTracing.TracePathsFromIntercepts<TPathPoint>(field, maxError), offset);
    }

    private static FloCurves.V0_8_0.Bezier.Curve<TPoint> ToV080<TPoint>(Curve<TPoint> curve)
        where TPoint : struct, ICoordinate<TPoint>
        => FloCurves.V0_8_0.Bezier.Curve<TPoint>.FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint);

    private static IReadOnlyList<BezierPath<TPoint>> Translate<TPoint>(IEnumerable<BezierPath<TPoint>> paths, Coord2 offset)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var pointOffset = TPoint.FromComponents([offset.X, offset.Y]);
        return paths.Select(path => BezierPath<TPoint>.FromPoints(
            path.StartPoint + pointOffset,
            path.Segments.Select(segment => new PathSegment<TPoint>(
                segment.Control1 + pointOffset, segment.Control2 + pointOffset, segment.EndPoint + pointOffset)))).ToArray();
    }

    private sealed class BrushAdapter<TDaub>(IDaubBrush<TDaub> brush)
        : FloCurves.V0_8_0.Vectorize.IDaubBrush<V080ColumnDistanceFieldAdapter<TDaub>>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        public (V080ColumnDistanceFieldAdapter<TDaub> Daub,
            FloCurves.V0_8_0.Vectorize.ContourPosition Position)? CreateDaub(double centerX, double centerY, double radius)
        {
            var result = brush.CreateDaub(centerX, centerY, radius);
            return result is { } value
                ? (new V080ColumnDistanceFieldAdapter<TDaub>(value.Daub),
                    new FloCurves.V0_8_0.Vectorize.ContourPosition(value.Position.X, value.Position.Y))
                : null;
        }
    }
}
