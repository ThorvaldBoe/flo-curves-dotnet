using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Samples variable-radius 3D Bézier strokes into positioned 2D brush daubs.</summary>
public static class BrushStrokeSampling
{
    /// <summary>Walks the projected curve at approximately even spacing and returns daubs plus their source-coordinate offset.</summary>
    public static (IEnumerable<(TDaub Daub, ContourPosition Position)> Daubs, Coord2 Offset) DaubsFromCurve<TPoint, TDaub>(
        IDaubBrush<TDaub> brush, Curve<TPoint> curve, double step, double maxError)
        where TPoint : ICoordinate3D<TPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        ArgumentNullException.ThrowIfNull(brush);
        ArgumentNullException.ThrowIfNull(curve);
        var (positionCurve, radiusCurve) = ProjectCurve(curve);
        var positionBounds = positionCurve.BoundingBox();
        var radiusBounds = radiusCurve.BoundingBox();
        var margin = Math.Ceiling(Math.Max(radiusBounds.Max.Value, 0d)) + 2d;
        var offset = new Coord2(positionBounds.Min.X - margin, positionBounds.Min.Y - margin);
        var shiftedCurve = Shift(positionCurve, offset);

        var daubs = CurveWalking.WalkCurveEvenlyMap(shiftedCurve, step, maxError, section =>
        {
            var t = section.TForT(0.5d);
            var position = shiftedCurve.PointAtPos(t);
            var radius = radiusCurve.PointAtPos(t).Value;
            return brush.CreateDaub(position.X, position.Y, radius);
        }).Where(daub => daub.HasValue).Select(daub => daub!.Value);

        return (daubs, offset);
    }

    /// <summary>Walks each path segment, dropping the repeated first daub at joins between segments.</summary>
    public static (IEnumerable<(TDaub Daub, ContourPosition Position)> Daubs, Coord2 Offset) DaubsFromPath<TPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double maxError)
        where TPoint : ICoordinate3D<TPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        ArgumentNullException.ThrowIfNull(brush);
        ArgumentNullException.ThrowIfNull(path);

        var curves = new List<(Curve<Coord2> Position, Curve<Coord1> Radius)>();
        var start = path.StartPoint;
        foreach (var segment in path.Segments)
        {
            var curve = Curve<TPoint>.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
            curves.Add(ProjectCurve(curve));
            start = segment.EndPoint;
        }
        if (curves.Count == 0) return (Enumerable.Empty<(TDaub Daub, ContourPosition Position)>(), Coord2.Origin);

        var minX = double.PositiveInfinity;
        var minY = double.PositiveInfinity;
        var maxRadius = 0d;
        foreach (var (positionCurve, radiusCurve) in curves)
        {
            var positionBounds = positionCurve.BoundingBox();
            minX = Math.Min(minX, positionBounds.Min.X);
            minY = Math.Min(minY, positionBounds.Min.Y);
            maxRadius = Math.Max(maxRadius, radiusCurve.BoundingBox().Max.Value);
        }
        var margin = Math.Ceiling(Math.Max(maxRadius, 0d)) + 2d;
        var offset = new Coord2(minX - margin, minY - margin);

        var daubs = EnumeratePathDaubs(brush, curves, offset, step, maxError);
        return (daubs, offset);
    }

    /// <summary>Samples, unions, traces, and offsets a curve-defined brush stroke.</summary>
    public static IReadOnlyList<BezierPath<TPathPoint>> TracePathsFromCurve<TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, Curve<TPoint> curve, double step, double accuracy)
        where TPoint : ICoordinate3D<TPoint>
        where TPathPoint : ICoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        var (daubs, offset) = DaubsFromCurve(brush, curve, step, accuracy);
        var field = DaubBrushDistanceField<TDaub>.FromDaubs(daubs);
        var paths = ContourTracing.TracePathsFromDistanceField<TPathPoint>(field, accuracy);
        var pointOffset = TPathPoint.FromComponents(new[] { offset.X, offset.Y });
        return paths.Select(path => path.WithOffset(pointOffset)).ToArray();
    }

    /// <summary>Samples, unions, traces, and offsets a path-defined brush stroke.</summary>
    public static IReadOnlyList<BezierPath<TPathPoint>> TracePathsFromPath<TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double accuracy)
        where TPoint : ICoordinate3D<TPoint>
        where TPathPoint : ICoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        var (daubs, offset) = DaubsFromPath(brush, path, step, accuracy);
        var field = DaubBrushDistanceField<TDaub>.FromDaubs(daubs);
        var paths = ContourTracing.TracePathsFromDistanceField<TPathPoint>(field, accuracy);
        var pointOffset = TPathPoint.FromComponents(new[] { offset.X, offset.Y });
        return paths.Select(result => result.WithOffset(pointOffset)).ToArray();
    }

    /// <summary>Traces a path-defined stroke using row and column intercepts for contour fitting.</summary>
    public static IReadOnlyList<BezierPath<TPathPoint>> TracePathsFromPathUsingIntercepts<TPoint, TPathPoint, TDaub>(
        IDaubBrush<TDaub> brush, IBezierPath<TPoint> path, double step, double accuracy)
        where TPoint : ICoordinate3D<TPoint>
        where TPathPoint : ICoordinate2D<TPathPoint>
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        var (daubs, offset) = DaubsFromPath(brush, path, step, accuracy);
        var field = DaubBrushDistanceField<TDaub>.FromDaubs(daubs);
        var paths = ContourTracing.TracePathsFromIntercepts<TPathPoint>(field, accuracy);
        var pointOffset = TPathPoint.FromComponents(new[] { offset.X, offset.Y });
        return paths.Select(result => result.WithOffset(pointOffset)).ToArray();
    }

    private static IEnumerable<(TDaub Daub, ContourPosition Position)> EnumeratePathDaubs<TDaub>(
        IDaubBrush<TDaub> brush, IReadOnlyList<(Curve<Coord2> Position, Curve<Coord1> Radius)> curves,
        Coord2 offset, double step, double maxError)
        where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
    {
        for (var index = 0; index < curves.Count; index++)
        {
            var (positionCurve, radiusCurve) = curves[index];
            var shiftedCurve = Shift(positionCurve, offset);
            var samples = CurveWalking.WalkCurveEvenlyMap(shiftedCurve, step, maxError, section =>
            {
                var (tMin, tMax) = section.OriginalCurveTValues();
                var t = (tMin + tMax) / 2d;
                var position = shiftedCurve.PointAtPos(t);
                var radius = radiusCurve.PointAtPos(t).Value;
                return brush.CreateDaub(position.X, position.Y, radius);
            });
            foreach (var sample in index == 0 ? samples : samples.Skip(1))
                if (sample is { } daub) yield return daub;
        }
    }

    private static (Curve<Coord2> Position, Curve<Coord1> Radius) ProjectCurve<TPoint>(Curve<TPoint> curve)
        where TPoint : ICoordinate3D<TPoint>
    {
        var start = curve.StartPoint;
        var (control1, control2) = curve.ControlPoints;
        var end = curve.EndPoint;
        var position = Curve<Coord2>.FromPoints(new Coord2(start.X, start.Y),
            (new Coord2(control1.X, control1.Y), new Coord2(control2.X, control2.Y)), new Coord2(end.X, end.Y));
        var radius = Curve<Coord1>.FromPoints(new Coord1(start.Z),
            (new Coord1(control1.Z), new Coord1(control2.Z)), new Coord1(end.Z));
        return (position, radius);
    }

    private static Curve<Coord2> Shift(Curve<Coord2> curve, Coord2 offset)
        => Curve<Coord2>.FromPoints(curve.StartPoint - offset,
            (curve.ControlPoints.Control1 - offset, curve.ControlPoints.Control2 - offset), curve.EndPoint - offset);
}
