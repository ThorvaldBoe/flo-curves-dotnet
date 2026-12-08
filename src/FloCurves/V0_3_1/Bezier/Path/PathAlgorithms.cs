using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier.Path;

public static class PathAlgorithms
{
    public static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsLine<TPoint>(
        IBezierPath<TPoint> path, TPoint lineStart, TPoint lineEnd) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => IntersectsPathLine(path, lineStart, lineEnd);

    public static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsLine<TLine, TPoint>(
        IBezierPath<TPoint> path, TLine line)
        where TLine : FloCurves.V0_3_1.Line.ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => IntersectsPathLine(path, line.Points.Start, line.Points.End);

    /// <summary>Intersects every path segment with the finite line segment between the supplied points.</summary>
    public static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsLine<TPoint>(
        IBezierPath<TPoint> path, (TPoint Start, TPoint End) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => IntersectsLine(path, line.Start, line.End);
    public static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsRay<TPoint>(
        IBezierPath<TPoint> path, TPoint rayStart, TPoint rayEnd) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => IntersectsPathRay(path, rayStart, rayEnd);

    public static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsRay<TLine, TPoint>(
        IBezierPath<TPoint> path, TLine ray)
        where TLine : FloCurves.V0_3_1.Line.ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => IntersectsPathRay(path, ray.Points.Start, ray.Points.End);

    public static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsRay<TPoint>(
        IBezierPath<TPoint> path, (TPoint Start, TPoint End) ray)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => IntersectsRay(path, ray.Start, ray.End);
    public static IReadOnlyList<((nuint SegmentIndex, double CurveT) First, (nuint SegmentIndex, double CurveT) Second)> IntersectsPath<TPoint>(
        IBezierPath<TPoint> first, IBezierPath<TPoint> second, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var firstCurves = BezierPathConversions.ToCurves<TPoint, Curve<TPoint>>(first).ToArray();
        var secondCurves = BezierPathConversions.ToCurves<TPoint, Curve<TPoint>>(second).ToArray();
        var secondBounds = secondCurves.Select(curve => curve.BoundingBox()).ToArray();
        var intersections = new List<((nuint, double), (nuint, double))>();
        for (var firstIndex = 0; firstIndex < firstCurves.Length; firstIndex++)
        {
            var firstBounds = firstCurves[firstIndex].BoundingBox();
            for (var secondIndex = 0; secondIndex < secondCurves.Length; secondIndex++)
            {
                if (!Overlaps(firstBounds, secondBounds[secondIndex])) continue;
                var curveIntersections = FloCurves.V0_3_1.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(
                    firstCurves[firstIndex], secondCurves[secondIndex], accuracy);
                intersections.AddRange(curveIntersections.Select(hit => ((checked((nuint)firstIndex), hit.FirstT), (checked((nuint)secondIndex), hit.SecondT))));
            }
        }
        return intersections;
    }

    public static bool ContainsPoint<TPoint>(IBezierPath<TPoint> path, TPoint point) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var bounds = path.BoundingBox<Bounds<TPoint>>();
        var min = bounds.Min;
        var max = bounds.Max;
        if (min.X > point.X || max.X < point.X || min.Y > point.Y || max.Y < point.Y) return false;

        var rayStart = max + TPoint.FromComponents([0.01d, 0.01d]);
        var rayDirection = point - rayStart;
        var curves = BezierPathConversions.ToCurves<TPoint, Curve<TPoint>>(path).ToArray();
        var segments = curves.Select(curve => new BezierPathRayCollisions.Segment<TPoint>(curve.StartPoint,
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint)).ToArray();
        var collisions = BezierPathRayCollisions.Find(segments, rayStart, point,
            index => FloCurves.V0_3_1.Bezier.BezierAlgorithms.CurveIntersectsRay(curves[index], (rayStart, point)),
            (index, t) => FloCurves.V0_3_1.Bezier.Tangent<TPoint>.From(curves[index]).At(t),
            useTotalLineTOrdering: true);
        var totalDirection = 0;
        foreach (var collision in collisions)
        {
            if (collision.LineT > 1d) break;
            var normal = FloCurves.V0_3_1.Bezier.CurveGeometryExtensions.NormalAtPos(curves[collision.SegmentIndex], collision.CurveT);
            totalDirection += FloCurves.Internal.RustFloatMath.SignumAsInt(rayDirection.X * normal.X + rayDirection.Y * normal.Y);
        }

        return totalDirection != 0;
    }

    public static bool IsClockwise<TPoint>(this IBezierPath<TPoint> path) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => PointsAreClockwise(path.GetSegments().Select(segment => segment.EndPoint));

    /// <summary>Tests polygon points using the pinned upward-positive Y convention.</summary>
    public static bool PointsAreClockwise<TPoint>(IEnumerable<TPoint> points) where TPoint : struct, ICoordinate2D<TPoint>
    {
        using var enumerator = points.GetEnumerator();
        if (!enumerator.MoveNext()) return true;
        var first = enumerator.Current;
        var previous = first;
        var total = 0d;
        while (enumerator.MoveNext())
        {
            var current = enumerator.Current;
            total += (current.X - previous.X) * (current.Y + previous.Y);
            previous = current;
        }
        total += (first.X - previous.X) * (first.Y + previous.Y);
        return total >= 0d;
    }

    private static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsPathLine<TPoint>(
        IBezierPath<TPoint> path, TPoint lineStart, TPoint lineEnd) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = new List<(nuint, double, double)>();
        var curves = BezierPathConversions.ToCurves<TPoint, Curve<TPoint>>(path).ToArray();
        for (var segmentIndex = 0; segmentIndex < curves.Length; segmentIndex++)
            result.AddRange(FloCurves.V0_3_1.Bezier.BezierAlgorithms.CurveIntersectsLine(curves[segmentIndex], (lineStart, lineEnd))
                .Select(hit => (checked((nuint)segmentIndex), hit.CurveT, hit.LineT)));
        return result;
    }

    private static IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)> IntersectsPathRay<TPoint>(
        IBezierPath<TPoint> path, TPoint rayStart, TPoint rayEnd) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = new List<(nuint, double, double)>();
        var curves = BezierPathConversions.ToCurves<TPoint, Curve<TPoint>>(path).ToArray();
        for (var segmentIndex = 0; segmentIndex < curves.Length; segmentIndex++)
            result.AddRange(FloCurves.V0_3_1.Bezier.BezierAlgorithms.CurveIntersectsLine(curves[segmentIndex], (rayStart, rayEnd))
                .Select(hit => (checked((nuint)segmentIndex), hit.CurveT, hit.LineT)));
        return result;
    }

    private static bool Overlaps<TPoint>((TPoint Min, TPoint Max) first, (TPoint Min, TPoint Max) second)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => first.Min.X <= second.Max.X && second.Min.X <= first.Max.X
            && first.Min.Y <= second.Max.Y && second.Min.Y <= first.Max.Y;
}
