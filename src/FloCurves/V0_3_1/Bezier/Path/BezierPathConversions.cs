using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Generic conversions for any path implementation at the 0.3.1 baseline.</summary>
public static class BezierPathConversions
{
    public static IEnumerable<TCurve> ToCurves<TPoint, TCurve>(IBezierPath<TPoint> path)
        where TPoint : struct, ICoordinate<TPoint>
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
    {
        var start = path.StartPoint;
        foreach (var segment in path.GetSegments())
        {
            yield return TCurve.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
            start = segment.EndPoint;
        }
    }
}
