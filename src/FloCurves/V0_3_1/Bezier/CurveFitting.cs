using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>Fits cubic Bézier curves to ordered point samples using the pinned 0.3.1 algorithm.</summary>
public static partial class CurveFitting
{
    private const int MaxPointsToFit = 100;

    public static IReadOnlyList<Curve<TPoint>>? FitCurve<TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TPoint : struct, ICoordinate<TPoint>
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2) return null;

        var results = new List<Curve<TPoint>>();
        var blocks = ((points.Count - 1) / MaxPointsToFit) + 1;
        for (var block = 0; block < blocks; block++)
        {
            var start = block * MaxPointsToFit;
            var count = Math.Min(MaxPointsToFit, points.Count - start);
            if (count < 2) continue;
            var subset = points.Skip(start).Take(count).ToArray();
            var fitted = FitCurveCubic(subset, CubicBezierFitter.StartTangent(subset),
                CubicBezierFitter.EndTangent(subset), maxError);
            results.AddRange(fitted);
        }
        return results;
    }

    public static IReadOnlyList<Curve<TPoint>> FitCurveCubic<TPoint>(IReadOnlyList<TPoint> points,
        TPoint startTangent, TPoint endTangent, double maxError)
        where TPoint : struct, ICoordinate<TPoint>
        => CubicBezierFitter.FitLegacyFactory<Curve<TPoint>, TPoint>(
            points, startTangent, endTangent, maxError);
}
