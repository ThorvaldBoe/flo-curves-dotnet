using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class CircularArcGeometry
{
    internal static (TPoint StartPoint, TPoint Control1, TPoint Control2, TPoint EndPoint) ToBezier<TPoint>(
        TPoint center, double radius, double startRadians, double endRadians)
        where TPoint : ICoordinate2D<TPoint>
    {
        var theta = endRadians - startRadians;
        // The source formula divides by sin(theta / 2), which is zero for an
        // exactly empty sweep. Preserve the C# API's finite point-arc behavior
        // for that degenerate input, then mirror the Rust operation order for
        // all non-empty sweeps (important for raster boundary parity).
        if (theta == 0d)
        {
            var point = TPoint.FromComponents([
                center.X + radius * Math.Sin(startRadians),
                center.Y + radius * Math.Cos(startRadians)]);
            return (point, point, point, point);
        }

        var halfTheta = theta / 2d;
        var x0 = Math.Cos(halfTheta);
        var y0 = Math.Sin(halfTheta);
        var x1 = (4d - x0) / 3d;
        var y1 = ((1d - x0) * (3d - x0)) / (3d * y0);
        var x2 = x1;
        var y2 = -y1;
        var x3 = x0;
        var y3 = -y0;

        var angle = -(Math.PI / 2d - halfTheta) + startRadians;
        var cosAngle = Math.Cos(angle);
        var sinAngle = Math.Sin(angle);
        (x0, y0) = Rotate(x0, y0, cosAngle, sinAngle);
        (x1, y1) = Rotate(x1, y1, cosAngle, sinAngle);
        (x2, y2) = Rotate(x2, y2, cosAngle, sinAngle);
        (x3, y3) = Rotate(x3, y3, cosAngle, sinAngle);

        x0 *= radius; y0 *= radius;
        x1 *= radius; y1 *= radius;
        x2 *= radius; y2 *= radius;
        x3 *= radius; y3 *= radius;

        x0 += center.X; y0 += center.Y;
        x1 += center.X; y1 += center.Y;
        x2 += center.X; y2 += center.Y;
        x3 += center.X; y3 += center.Y;

        return (TPoint.FromComponents([x0, y0]), TPoint.FromComponents([x1, y1]),
            TPoint.FromComponents([x2, y2]), TPoint.FromComponents([x3, y3]));
    }

    private static (double X, double Y) Rotate(double x, double y, double cos, double sin)
        => (x * cos + y * sin, x * -sin + y * cos);
}
