using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class CircularArcGeometry
{
    internal static (TPoint StartPoint, TPoint Control1, TPoint Control2, TPoint EndPoint) ToBezier<TPoint>(
        TPoint center, double radius, double startRadians, double endRadians)
        where TPoint : ICoordinate2D<TPoint>
    {
        var theta = endRadians - startRadians;
        var nx0 = Math.Sin(startRadians);
        var ny0 = Math.Cos(startRadians);
        var nx1 = Math.Sin(endRadians);
        var ny1 = Math.Cos(endRadians);
        var tx0 = ny0;
        var ty0 = -nx0;
        var tx1 = ny1;
        var ty1 = -nx1;
        var x0 = center.X + nx0 * radius;
        var y0 = center.Y + ny0 * radius;
        var x3 = center.X + nx1 * radius;
        var y3 = center.Y + ny1 * radius;
        var ratio = (4d / 3d) * Math.Tan(theta / 4d);
        var x1 = x0 + radius * ratio * tx0;
        var y1 = y0 + radius * ratio * ty0;
        var x2 = x3 - radius * ratio * tx1;
        var y2 = y3 - radius * ratio * ty1;

        return (TPoint.FromComponents([x0, y0]), TPoint.FromComponents([x1, y1]),
            TPoint.FromComponents([x2, y2]), TPoint.FromComponents([x3, y3]));
    }
}
