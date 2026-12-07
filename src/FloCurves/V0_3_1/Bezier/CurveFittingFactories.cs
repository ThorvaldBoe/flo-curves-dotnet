using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>Caller-selected curve-factory adapters for the pinned 0.3.1 fitting operations.</summary>
public static partial class CurveFitting
{
    public static IReadOnlyList<TCurve>? FitCurve<TCurve, TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2) return null;

        var results = new List<TCurve>();
        var blocks = ((points.Count - 1) / MaxPointsToFit) + 1;
        for (var block = 0; block < blocks; block++)
        {
            var start = block * MaxPointsToFit;
            var count = Math.Min(MaxPointsToFit, points.Count - start);
            if (count < 2) continue;
            var subset = points.Skip(start).Take(count).ToArray();
            results.AddRange(CubicBezierFitter.FitLegacyFactory<TCurve, TPoint>(
                subset, CubicBezierFitter.StartTangent(subset), CubicBezierFitter.EndTangent(subset), maxError));
        }
        return results;
    }

    public static IReadOnlyList<TCurve> FitCurveCubic<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        TPoint startTangent, TPoint endTangent, double maxError)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => CubicBezierFitter.FitLegacyFactory<TCurve, TPoint>(
            points, startTangent, endTangent, maxError);
}
