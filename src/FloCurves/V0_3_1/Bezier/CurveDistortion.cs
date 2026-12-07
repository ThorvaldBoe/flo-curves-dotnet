using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Supplemental.V0_3_1.Bezier;

/// <summary>Distorts curves and paths by mapping sampled points, then fitting new cubic curves.</summary>
public static class CurveDistortion
{
    /// <summary>Distorts a curve using a point-and-parameter mapping.</summary>
    public static IReadOnlyList<Curve<TPoint>>? DistortCurve<TPoint>(Curve<TPoint> curve,
        Func<TPoint, double, TPoint> distort, double stepLength, double maxError)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var points = Sample(curve, stepLength)
            .Select(sample => distort(sample.Point, sample.T))
            .ToArray();
        return CurveFitting.FitCurve<TPoint>(points, maxError);
    }

    /// <summary>Distorts each path segment and returns null for an empty path or failed curve fit.</summary>
    public static BezierPath<TPoint>? DistortPath<TPoint>(BezierPath<TPoint> path,
        Func<TPoint, Curve<TPoint>, double, TPoint> distort, double stepLength, double maxError)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var sourceCurves = path.ToCurves();
        if (sourceCurves.Length == 0) return null;

        var startPoint = distort(path.StartPoint, sourceCurves[0], 0d);
        var segments = new List<PathSegment<TPoint>>();
        foreach (var curve in sourceCurves)
        {
            var points = Sample(curve, stepLength)
                .Select(sample => distort(sample.Point, curve, sample.T))
                .ToArray();
            var fitted = CurveFitting.FitCurve<TPoint>(points, maxError);
            if (fitted is null) return null;
            segments.AddRange(fitted.Select(item => new PathSegment<TPoint>(
                item.ControlPoints.Control1, item.ControlPoints.Control2, item.EndPoint)));
        }
        return BezierPath<TPoint>.FromPoints(startPoint, segments);
    }

    private static IEnumerable<(TPoint Point, double T)> Sample<TPoint>(Curve<TPoint> curve, double stepLength)
        where TPoint : struct, ICoordinate<TPoint>
    {
        foreach (var section in CurveWalking.WalkCurveEvenly(curve, stepLength, stepLength / 4d))
        {
            var (t, _) = section.OriginalCurveTValues();
            yield return (curve.PointAtPos(t), t);
        }
        yield return (curve.PointAtPos(1d), 1d);
    }
}
