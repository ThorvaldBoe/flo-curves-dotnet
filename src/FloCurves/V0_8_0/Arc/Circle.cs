using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.V0_8_0.Arc;

/// <summary>Represents a circle in two dimensions.</summary>
public struct Circle<TPoint> where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    public TPoint Center { get; set; }
    public double Radius { get; set; }

    public Circle(TPoint center, double radius) => (Center, Radius) = (center, radius);

    public CircularArc<TPoint> Arc(double startRadians, double endRadians)
        => new(Center, Radius, startRadians, endRadians);

    public Curve<TPoint>[] ToCurves()
        => ToCurves<Curve<TPoint>>();

    public TCurve[] ToCurves<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
    {
        const double sectionAngle = Math.PI / 2d;
        var startAngle = Math.PI / 4d;
        // Match Rust's materialized angle list and its per-arc end-angle addition order.
        var angles = new[]
        {
            startAngle,
            startAngle + sectionAngle,
            startAngle + sectionAngle * 2d,
            startAngle + sectionAngle * 3d
        };
        var circle = this;
        return angles
            .Select(angle => circle.Arc(angle, angle + sectionAngle).ToBezierCurve<TCurve>())
            .ToArray();
    }

    public BezierPath<TPoint> ToPath()
        => ToPath<BezierPath<TPoint>>();

    public TPath ToPath<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
    {
        var curves = ToCurves<Curve<TPoint>>();
        var segments = curves.Select(curve => new PathSegment<TPoint>(
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));
        return TPath.FromPoints(curves[0].StartPoint, segments);
    }
}

/// <summary>An arc of a circle, specified by start and end angles in radians.</summary>
public readonly struct CircularArc<TPoint> where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private readonly TPoint center;
    private readonly double radius;
    private readonly double startRadians;
    private readonly double endRadians;

    internal CircularArc(TPoint center, double radius, double startRadians, double endRadians)
        => (this.center, this.radius, this.startRadians, this.endRadians)
            = (center, radius, startRadians, endRadians);

    /// <summary>Approximates this arc with one cubic Bézier curve. Accuracy degrades for sweeps over 90 degrees.</summary>
    public Curve<TPoint> ToBezierCurve()
        => ToBezierCurve<Curve<TPoint>>();

    public TCurve ToBezierCurve<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
    {
        var arc = CircularArcGeometry.ToBezier(center, radius, startRadians, endRadians);
        return TCurve.FromPoints(arc.StartPoint, (arc.Control1, arc.Control2), arc.EndPoint);
    }
}
