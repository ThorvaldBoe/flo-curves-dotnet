using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.V0_8_1.Bezier;

/// <summary>Fits cubic Bézier curves using the flo_curves 0.8.1 fitting behavior.</summary>
public static partial class CurveFitting
{
    /// <summary>Fits ordered points using estimated endpoint tangents and 200 point blocks.</summary>
    public static IReadOnlyList<Curve<TPoint>>? FitCurve<TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TPoint : struct, ICoordinate<TPoint>
        => FitBlocks(points, maxError);

    /// <summary>Fits ordered points with caller-supplied endpoint tangent vectors.</summary>
    public static IReadOnlyList<Curve<TPoint>> FitCurveCubic<TPoint>(IReadOnlyList<TPoint> points,
        TPoint startTangent, TPoint endTangent, double maxError)
        where TPoint : struct, ICoordinate<TPoint>
        => CubicBezierFitter.Fit<TPoint>(points, startTangent, endTangent, maxError, useV081Refinement: true)
            .Select(ToCurve).ToArray();

    private static IReadOnlyList<Curve<TPoint>>? FitBlocks<TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (points.Count < 2) return null;
        var maxPoints = 200;
        if (points.Count >= maxPoints)
        {
            const int minimum = 50;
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
            var startTangent = CubicBezierFitter.StartTangent(subset);
            var endSamples = start + count + 1 < points.Count
                ? points.Skip(start).Take(count + 1).ToArray()
                : subset;
            var endTangent = CubicBezierFitter.EndTangent(endSamples);
            var fitted = CubicBezierFitter.Fit<TPoint>(subset, startTangent, endTangent, maxError,
                useV081Refinement: true);
            results.AddRange(fitted.Select(ToCurve));
        }
        return results;
    }

    private static Curve<TPoint> ToCurve<TPoint>((TPoint Start, TPoint Control1, TPoint Control2, TPoint End) points)
        where TPoint : struct, ICoordinate<TPoint>
        => Curve<TPoint>.FromPoints(points.Start, (points.Control1, points.Control2), points.End);
}
