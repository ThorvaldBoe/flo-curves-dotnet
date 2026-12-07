using FloCurves.V0_8_0.Bezier;
using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.Supplemental.V0_8_0.Bezier;

/// <summary>A bounded-width line used by the Bézier curve clipping algorithm.</summary>
public sealed class FatLine
{
    private readonly BezierCurveCurveIntersection.FatLine inner;

    private FatLine(BezierCurveCurveIntersection.FatLine inner) => this.inner = inner;

    public bool IsFlat => inner.IsFlat;

    public double Distance<TPoint>(TPoint point) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => inner.Distance(point);

    /// <summary>Maps the curve to signed distance from this line and its corresponding uniform parameter.</summary>
    public Curve<TPoint> DistanceCurve<TPoint>(Curve<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(curve);
        var control = curve.ControlPoints;
        return Curve<TPoint>.FromPoints(
            TPoint.FromComponents(stackalloc double[2] { Distance(curve.StartPoint), 0d }),
            (TPoint.FromComponents(stackalloc double[2] { Distance(control.Control1), 1d / 3d }),
             TPoint.FromComponents(stackalloc double[2] { Distance(control.Control2), 2d / 3d })),
            TPoint.FromComponents(stackalloc double[2] { Distance(curve.EndPoint), 1d }));
    }

    public TCurveOut DistanceCurve<TCurveIn, TCurveOut, TPoint>(TCurveIn curve)
        where TCurveIn : IBezierCurve<TCurveIn, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var controls = curve.ControlPoints;
        return TCurveOut.FromPoints(
            TPoint.FromComponents(stackalloc double[2] { Distance(curve.StartPoint), 0d }),
            (TPoint.FromComponents(stackalloc double[2] { Distance(controls.Control1), 1d / 3d }),
             TPoint.FromComponents(stackalloc double[2] { Distance(controls.Control2), 2d / 3d })),
            TPoint.FromComponents(stackalloc double[2] { Distance(curve.EndPoint), 1d }));
    }

    /// <summary>Returns the parameter interval that may intersect this fat line, or null when disjoint.</summary>
    public (double Min, double Max)? ClipT<TPoint>(Curve<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(curve);
        var controls = curve.ControlPoints;
        var points = new BezierCurveCurveIntersection.Span<TPoint>(
            curve.StartPoint, controls.Control1, controls.Control2, curve.EndPoint, 0d, 1d);
        return inner.ClipT<TPoint>(points);
    }

    public (double Min, double Max)? ClipT<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => inner.ClipT<TPoint>(GetSpan<TCurve, TPoint>(curve));

    public static FatLine FromCurve<TPoint>(Curve<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(curve);
        var controls = curve.ControlPoints;
        var points = new BezierCurveCurveIntersection.Span<TPoint>(
            curve.StartPoint, controls.Control1, controls.Control2, curve.EndPoint, 0d, 1d);
        return new(BezierCurveCurveIntersection.FatLine.FromCurve<TPoint>(points));
    }

    public static FatLine FromCurve<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => new(BezierCurveCurveIntersection.FatLine.FromCurve<TPoint>(GetSpan<TCurve, TPoint>(curve)));

    public static FatLine FromCurvePerpendicular<TPoint>(Curve<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(curve);
        var controls = curve.ControlPoints;
        var points = new BezierCurveCurveIntersection.Span<TPoint>(
            curve.StartPoint, controls.Control1, controls.Control2, curve.EndPoint, 0d, 1d);
        return new(BezierCurveCurveIntersection.FatLine.FromCurvePerpendicular<TPoint>(points));
    }

    public static FatLine FromCurvePerpendicular<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => new(BezierCurveCurveIntersection.FatLine.FromCurvePerpendicular<TPoint>(GetSpan<TCurve, TPoint>(curve)));

    private static BezierCurveCurveIntersection.Span<TPoint> GetSpan<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var controls = curve.ControlPoints;
        return new BezierCurveCurveIntersection.Span<TPoint>(
            curve.StartPoint, controls.Control1, controls.Control2, curve.EndPoint, 0d, 1d);
    }
}
