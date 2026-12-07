using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>Generic factory adapters for the pinned 0.8.0 distortion functions.</summary>
public static partial class CurveDistortion
{
    public static IReadOnlyList<TCurveOut>? DistortCurve<TCurveIn, TCurveOut, TPoint>(TCurveIn curve,
        Func<TPoint, double, TPoint> distort, double stepLength, double maxError)
        where TCurveIn : IBezierCurve<TCurveIn, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(distort);
        var points = CurveWalking.WalkCurveEvenly<TCurveIn, TPoint>(curve, stepLength, stepLength / 4d)
            .Select(section => section.OriginalCurveTValues().Min)
            .Append(1d)
            .Select(t => distort(curve.PointAtPos(t), t))
            .ToArray();
        return CurveFitting.FitCurve<TCurveOut, TPoint>(points, maxError);
    }

    public static OptionalValue<TPathOut> DistortPath<TPathOut, TPoint>(IBezierPath<TPoint> path,
        Func<TPoint, Curve<TPoint>, double, TPoint> distort, double stepLength, double maxError)
        where TPathOut : IBezierPathFactory<TPathOut, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(distort);
        var sourceCurves = BezierPathConversions.ToCurves<TPoint, Curve<TPoint>>(path).ToArray();
        if (sourceCurves.Length == 0) return OptionalValue<TPathOut>.None;

        var startPoint = distort(path.StartPoint, sourceCurves[0], 0d);
        var segments = new List<PathSegment<TPoint>>();
        foreach (var curve in sourceCurves)
        {
            var points = Sample(curve, stepLength).Select(sample => distort(sample.Point, curve, sample.T)).ToArray();
            var fitted = CurveFitting.FitCurve<TPoint>(points, maxError);
            if (fitted is null) return OptionalValue<TPathOut>.None;
            segments.AddRange(fitted.Select(item => new PathSegment<TPoint>(item.ControlPoints.Control1,
                item.ControlPoints.Control2, item.EndPoint)));
        }
        return OptionalValue<TPathOut>.Some(TPathOut.FromPoints(startPoint, segments));
    }
}
