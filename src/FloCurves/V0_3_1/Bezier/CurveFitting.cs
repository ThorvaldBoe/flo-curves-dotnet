using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>Fits cubic Bézier curves to ordered point samples.</summary>
public static class CurveFitting
{
    public static IReadOnlyList<Curve<TPoint>>? FitCurve<TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TPoint : ICoordinate<TPoint>
    {
        if (points.Count < 2) return null;
        var results = new List<Curve<TPoint>>();
        var blocks = ((points.Count - 1) / 100) + 1;
        for (var block = 0; block < blocks; block++)
        {
            var start = block * 100;
            var count = Math.Min(100, points.Count - start);
            if (count < 2) continue;
            var subset = points.Skip(start).Take(count).ToArray();
            var fitted = CubicBezierFitter.Fit<TPoint>(subset,
                CubicBezierFitter.StartTangent(subset), CubicBezierFitter.EndTangent(subset), maxError,
                reparameterizeBeforeError: false, maxIterations: 4);
            results.AddRange(fitted.Select(ToCurve));
        }
        return results;
    }

    public static IReadOnlyList<Curve<TPoint>> FitCurveCubic<TPoint>(IReadOnlyList<TPoint> points,
        TPoint startTangent, TPoint endTangent, double maxError)
        where TPoint : ICoordinate<TPoint>
        => CubicBezierFitter.Fit<TPoint>(points, startTangent, endTangent, maxError,
            reparameterizeBeforeError: false, maxIterations: 4).Select(ToCurve).ToArray();

    private static Curve<TPoint> ToCurve<TPoint>((TPoint Start, TPoint Control1, TPoint Control2, TPoint End) points)
        where TPoint : ICoordinate<TPoint>
        => Curve<TPoint>.FromPoints(points.Start, (points.Control1, points.Control2), points.End);
}
