using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

public static class PathAlgorithms
{
    public static bool IsClockwise<TPoint>(this BezierPath<TPoint> path) where TPoint : ICoordinate2D<TPoint>
        => PointsAreClockwise(path.Segments.Select(segment => segment.EndPoint));

    /// <summary>Tests polygon points using the pinned upward-positive Y convention.</summary>
    public static bool PointsAreClockwise<TPoint>(IEnumerable<TPoint> points) where TPoint : ICoordinate2D<TPoint>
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
}
