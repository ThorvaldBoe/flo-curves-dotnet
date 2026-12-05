using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>Fits cubic Bézier curves to ordered point samples.</summary>
public static class CurveFitting
{
    public static IReadOnlyList<Curve<TPoint>>? FitCurve<TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TPoint : ICoordinate<TPoint>
        => FitBlocks(points, maxError, loop: false);

    /// <summary>Fits a closed sampled path using tangent estimates that wrap across the join.</summary>
    public static IReadOnlyList<Curve<TPoint>>? FitCurveLoop<TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TPoint : ICoordinate<TPoint>
        => FitBlocks(points, maxError, loop: true);

    public static IReadOnlyList<Curve<TPoint>> FitCurveCubic<TPoint>(IReadOnlyList<TPoint> points,
        TPoint startTangent, TPoint endTangent, double maxError)
        where TPoint : ICoordinate<TPoint>
        => CubicBezierFitter.Fit<TPoint>(points, startTangent, endTangent, maxError,
            reparameterizeBeforeError: true, maxIterations: 3).Select(ToCurve).ToArray();

    private static IReadOnlyList<Curve<TPoint>>? FitBlocks<TPoint>(IReadOnlyList<TPoint> points, double maxError, bool loop)
        where TPoint : ICoordinate<TPoint>
    {
        if (points.Count < 2) return null;
        var maxPoints = 200;
        if (points.Count >= maxPoints)
        {
            var minimum = maxPoints / 4;
            while (maxPoints > minimum && points.Count % maxPoints < minimum) maxPoints--;
        }
        var results = new List<Curve<TPoint>>();
        var blocks = ((points.Count - 1) / maxPoints) + 1;
        for (var block = 0; block < blocks; block++)
        {
            var start = block * maxPoints;
            var count = Math.Min(maxPoints, points.Count - start);
            if (count < 2) continue;
            var subset = points.Skip(start).Take(count).ToArray();
            TPoint startTangent;
            TPoint endTangent;
            if (loop)
            {
                var startSamples = start <= 1
                    ? points.Skip(points.Count - 2).Take(2).ToArray()
                    : points.Skip(start - 2).Take(2).ToArray();
                var endSamples = start + count + 1 < points.Count
                    ? points.Skip(start + count).Take(2).ToArray()
                    : points.Take(2).ToArray();
                startTangent = CubicBezierFitter.StartTangent(startSamples);
                endTangent = CubicBezierFitter.EndTangent(endSamples);
            }
            else
            {
                startTangent = CubicBezierFitter.StartTangent(subset);
                endTangent = start + count + 1 < points.Count
                    ? CubicBezierFitter.EndTangent(points.Skip(start).Take(count + 1).ToArray())
                    : CubicBezierFitter.EndTangent(subset);
            }
            var fitted = CubicBezierFitter.Fit<TPoint>(subset, startTangent, endTangent, maxError,
                reparameterizeBeforeError: true, maxIterations: 3);
            results.AddRange(fitted.Select(ToCurve));
        }
        return results;
    }

    private static Curve<TPoint> ToCurve<TPoint>((TPoint Start, TPoint Control1, TPoint Control2, TPoint End) points)
        where TPoint : ICoordinate<TPoint>
        => Curve<TPoint>.FromPoints(points.Start, (points.Control1, points.Control2), points.End);
}
