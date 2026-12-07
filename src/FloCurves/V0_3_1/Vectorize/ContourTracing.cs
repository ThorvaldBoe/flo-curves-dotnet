using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;
using V080ContourTracing = FloCurves.V0_8_0.Vectorize.ContourTracing;
using V080DistanceField = FloCurves.V0_8_0.Vectorize.ISampledSignedDistanceField<FloCurves.V0_8_0.Vectorize.ISampledContour>;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>Marching-squares tracing for the flo_curves 0.3.1 sampled-contour API.</summary>
public static class ContourTracing
{
    public static IReadOnlyList<IReadOnlyList<ContourEdge>> TraceContoursFromSamples(ISampledContour contour)
    {
        ArgumentNullException.ThrowIfNull(contour);
        return ConvertEdges(V080ContourTracing.TraceContoursFromSamples(VectorizeAdapters.ToV080(contour)));
    }

    public static IReadOnlyList<IReadOnlyList<ContourEdge>> TraceContoursFromEdges(
        IEnumerable<(ContourPosition Position, ContourCell Cell)> edgeCells, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(edgeCells);
        var converted = edgeCells.Select(item => (
            new FloCurves.V0_8_0.Vectorize.ContourPosition(item.Position.X, item.Position.Y),
            new FloCurves.V0_8_0.Vectorize.ContourCell(item.Cell.Value)));
        return ConvertEdges(V080ContourTracing.TraceContoursFromEdges(converted, VectorizeAdapters.ToV080(size)));
    }

    public static IReadOnlyList<IReadOnlyList<TCoord>> TraceContoursFromIntercepts<TCoord>(IColumnSampledContour contour)
        where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        ArgumentNullException.ThrowIfNull(contour);
        return V080ContourTracing.TraceContoursFromIntercepts<TCoord>(VectorizeAdapters.ToV080(contour));
    }

    public static IReadOnlyList<IReadOnlyList<TCoord>> TraceContoursFromDistanceField<TCoord>(
        ISampledSignedDistanceField<ISampledContour> distanceField)
        where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        ArgumentNullException.ThrowIfNull(distanceField);
        return V080ContourTracing.TraceContoursFromDistanceField<TCoord>(new DistanceFieldAdapter(distanceField));
    }

    public static IReadOnlyList<BezierPath<TPoint>> TracePathsFromSamples<TPoint>(ISampledContour contour, double accuracy)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(contour);
        var contours = TraceContoursFromSamples(contour);
        var pointContours = contours.Select(loop => (IReadOnlyList<TPoint>)loop
            .Select(edge => edge.ToCoords(contour.Size))
            .Select(point => TPoint.FromComponents([point.X, point.Y]))
            .ToArray()).ToArray();
        return FitClosedContours(pointContours, accuracy);
    }

    public static IReadOnlyList<BezierPath<TPoint>> TracePathsFromIntercepts<TPoint>(IColumnSampledContour contour, double accuracy)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(contour);
        return FitClosedContours(TraceContoursFromIntercepts<TPoint>(contour), accuracy);
    }

    public static IReadOnlyList<BezierPath<TPoint>> TracePathsFromDistanceField<TPoint>(
        ISampledSignedDistanceField<ISampledContour> distanceField, double accuracy)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(distanceField);
        return FitClosedContours(TraceContoursFromDistanceField<TPoint>(distanceField), accuracy);
    }

    private static IReadOnlyList<IReadOnlyList<ContourEdge>> ConvertEdges(
        IReadOnlyList<IReadOnlyList<FloCurves.V0_8_0.Vectorize.ContourEdge>> loops)
        => loops.Select(loop => (IReadOnlyList<ContourEdge>)loop.Select(edge => new ContourEdge(edge.Value)).ToArray()).ToArray();

    private static IReadOnlyList<BezierPath<TPoint>> FitClosedContours<TPoint>(
        IEnumerable<IReadOnlyList<TPoint>> contours, double accuracy)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var paths = new List<BezierPath<TPoint>>();
        foreach (var points in contours)
        {
            var curves = CurveFitting.FitCurve(points, accuracy);
            if (curves is not { Count: > 0 }) continue;
            var segments = curves.Select(curve => new PathSegment<TPoint>(
                curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));
            paths.Add(BezierPath<TPoint>.FromPoints(curves[0].StartPoint, segments));
        }
        return paths;
    }

    private sealed class DistanceFieldAdapter(ISampledSignedDistanceField<ISampledContour> source) : V080DistanceField
    {
        public FloCurves.V0_8_0.Vectorize.ContourSize FieldSize => VectorizeAdapters.ToV080(source.FieldSize);
        public double DistanceAtPoint(FloCurves.V0_8_0.Vectorize.ContourPosition position)
            => source.DistanceAtPoint(new ContourPosition(position.X, position.Y));
        public FloCurves.V0_8_0.Vectorize.ISampledContour AsContour => VectorizeAdapters.ToV080(source.AsContour);
    }
}
