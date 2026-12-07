using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>Caller-selected curve-factory adapters for 0.8.0 fitting operations.</summary>
public static partial class CurveFitting
{
    public static IReadOnlyList<TCurve>? FitCurve<TCurve, TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => FitBlocksFactory<TCurve, TPoint>(points, maxError, loop: false);

    public static IReadOnlyList<TCurve>? FitCurveLoop<TCurve, TPoint>(IReadOnlyList<TPoint> points, double maxError)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => FitBlocksFactory<TCurve, TPoint>(points, maxError, loop: true);

    public static IReadOnlyList<TCurve> FitCurveCubic<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        TPoint startTangent, TPoint endTangent, double maxError)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => CubicBezierFitter.FitFactory<TCurve, TPoint>(points, startTangent, endTangent, maxError);

    private static IReadOnlyList<TCurve>? FitBlocksFactory<TCurve, TPoint>(
        IReadOnlyList<TPoint> points, double maxError, bool loop)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (points.Count < 2) return null;
        const int maximumPoints = 200;
        var maxPoints = maximumPoints;
        if (points.Count >= maxPoints)
        {
            const int minimumPoints = maximumPoints / 4;
            while (maxPoints > minimumPoints && points.Count % maxPoints < minimumPoints) maxPoints--;
        }

        var results = new List<TCurve>();
        var blocks = ((points.Count - 1) / maxPoints) + 1;
        for (var block = 0; block < blocks; block++)
        {
            var start = block * maxPoints;
            var count = Math.Min(maxPoints, points.Count - start);
            if (count < 2) continue;
            var blockPoints = points.Skip(start).Take(count).ToArray();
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
                startTangent = CubicBezierFitter.StartTangent(blockPoints);
                var endSamples = start + count + 1 < points.Count
                    ? points.Skip(start).Take(count + 1).ToArray()
                    : blockPoints;
                endTangent = CubicBezierFitter.EndTangent(endSamples);
            }

            results.AddRange(CubicBezierFitter.FitFactory<TCurve, TPoint>(
                blockPoints, startTangent, endTangent, maxError));
        }
        return results;
    }
}
