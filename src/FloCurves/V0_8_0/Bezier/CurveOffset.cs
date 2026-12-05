using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>Approximates offset curves for the 0.8.0 algorithm family.</summary>
public static class CurveOffset
{
    /// <summary>Offsets a curve by a constant or linearly varying normal distance.</summary>
    public static IReadOnlyList<Curve<TPoint>> Offset<TPoint>(Curve<TPoint> curve, double initialOffset, double finalOffset)
        where TPoint : ICoordinate2D<TPoint>
        => OffsetLmsSampling(curve, t => (finalOffset - initialOffset) * t + initialOffset,
            _ => 0d, 32, 0.1d) ?? Array.Empty<Curve<TPoint>>();

    /// <summary>Fits a cubic sequence to normal and tangential offsets sampled along the source curve.</summary>
    public static IReadOnlyList<Curve<TPoint>>? OffsetLmsSampling<TPoint>(Curve<TPoint> curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT,
        uint subdivisions, double maxError)
        where TPoint : ICoordinate2D<TPoint>
    {
        if (subdivisions < 2) return null;

        var spans = FeatureSpans(curve);
        var parameters = new List<double>();
        foreach (var (start, end) in spans)
        {
            var step = (end - start) / subdivisions;
            for (var index = 0; index < subdivisions; index++)
                parameters.Add(start + step * index);
        }
        parameters.Add(1d);

        var samples = new List<TPoint>(parameters.Count);
        foreach (var t in parameters)
        {
            var point = curve.PointAtPos(t);
            var tangent = curve.TangentAtPos(t).ToUnitVector();
            var normal = curve.NormalAtPos(t).ToUnitVector();
            samples.Add(point + normal * normalOffsetForT(t) + tangent * tangentOffsetForT(t));
        }

        var startTangent = curve.TangentAtPos(0d).ToUnitVector();
        var endTangent = curve.TangentAtPos(1d).ToUnitVector() * -1d;
        return CurveFitting.FitCurveCubic(samples, startTangent, endTangent, maxError);
    }

    private static IReadOnlyList<(double Start, double End)> FeatureSpans<TPoint>(Curve<TPoint> curve)
        where TPoint : ICoordinate2D<TPoint>
    {
        var features = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        static double ClampFeature(double t) => t > 0.9999d ? 1d : t < 0.0001d ? 0d : t;
        return features.Kind switch
        {
            CurveFeatureKind.DoubleInflectionPoint => OrderedSpans(ClampFeature(features.FirstT), ClampFeature(features.SecondT)),
            CurveFeatureKind.Loop => LoopSpans(ClampFeature(features.FirstT), ClampFeature(features.SecondT)),
            CurveFeatureKind.SingleInflectionPoint when features.FirstT > 0.0001d && features.FirstT < 0.9999d
                => [(0d, features.FirstT), (features.FirstT, 1d)],
            _ => [(0d, 1d)]
        };
    }

    private static IReadOnlyList<(double Start, double End)> OrderedSpans(double first, double second)
        => second > first ? [(0d, first), (first, second), (second, 1d)]
            : [(0d, second), (second, first), (first, 1d)];

    private static IReadOnlyList<(double Start, double End)> LoopSpans(double first, double last)
    {
        var middle = (first + last) / 2d;
        return last > first ? [(0d, first), (first, middle), (middle, last), (last, 1d)]
            : [(0d, last), (last, middle), (middle, first), (first, 1d)];
    }
}
