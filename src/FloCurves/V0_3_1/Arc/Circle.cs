using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.V0_3_1.Arc;

/// <summary>Represents a circle in two dimensions.</summary>
public sealed class Circle<TPoint> where TPoint : ICoordinate2D<TPoint>
{
    public TPoint Center { get; }
    public double Radius { get; }

    public Circle(TPoint center, double radius) => (Center, Radius) = (center, radius);

    public CircularArc<TPoint> Arc(double startRadians, double endRadians)
        => new(Center, Radius, startRadians, endRadians);

    public Curve<TPoint>[] ToCurves()
    {
        const double sectionAngle = Math.PI / 2d;
        var startAngle = Math.PI / 4d;
        return Enumerable.Range(0, 4)
            .Select(index => Arc(startAngle + index * sectionAngle, startAngle + (index + 1) * sectionAngle)
                .ToBezierCurve())
            .ToArray();
    }

    public BezierPath<TPoint> ToPath()
    {
        var curves = ToCurves();
        var segments = curves.Select(curve => new PathSegment<TPoint>(
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));
        return BezierPath<TPoint>.FromPoints(curves[0].StartPoint, segments);
    }
}

/// <summary>An arc of a circle, specified by start and end angles in radians.</summary>
public sealed class CircularArc<TPoint> where TPoint : ICoordinate2D<TPoint>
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
    {
        var arc = CircularArcGeometry.ToBezier(center, radius, startRadians, endRadians);
        return Curve<TPoint>.FromPoints(arc.StartPoint, (arc.Control1, arc.Control2), arc.EndPoint);
    }
}
