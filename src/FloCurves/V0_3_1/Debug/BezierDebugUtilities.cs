using System.Globalization;
using System.Text;
using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.V0_3_1.Debug;

/// <summary>Diagnostic formatters corresponding to the flo_curves 0.8.0 debug module.</summary>
public static class BezierDebugUtilities
{
    /// <summary>Formats a path as a Rust SimpleBezierPath builder expression for reproducible diagnostics.</summary>
    public static string BezierPathToRustDefinition<TPoint>(IBezierPath<TPoint> path) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        var output = new StringBuilder("BezierPathBuilder::<SimpleBezierPath>::start(Coord2(");
        Point(output, path.StartPoint);
        output.Append("))");
        foreach (var segment in path.GetSegments())
        {
            output.Append("\n    .curve_to((Coord2("); Point(output, segment.Control1);
            output.Append("), Coord2("); Point(output, segment.Control2);
            output.Append(")), Coord2("); Point(output, segment.EndPoint); output.Append("))");
        }
        return output.Append("\n    .build()").ToString();
    }

    /// <summary>Formats a labeled graph path and optional rays as an SVG debugging scene.</summary>
    public static string GraphPathSvgString<TPoint>(GraphPath<TPoint, PathLabel> path, IEnumerable<(TPoint Start, TPoint End)> rays)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(rays);
        var edges = path.AllEdges().ToArray();
        var min = TPoint.Origin;
        var max = TPoint.Origin;
        var hasBounds = false;
        foreach (var edge in edges)
        {
            var bounds = edge.ToCurve().BoundingBox();
            if (!hasBounds) { min = bounds.Min; max = bounds.Max; hasBounds = true; }
            else
            {
                min = TPoint.FromSmallestComponents(min, bounds.Min);
                max = TPoint.FromBiggestComponents(max, bounds.Max);
            }
        }
        var scale = 1000d / (max.X - min.X);
        var output = new StringBuilder();
        var index = 0;
        foreach (var kinds in new[]
        {
            new[] { GraphPathEdgeKind.Uncategorised, GraphPathEdgeKind.Visited, GraphPathEdgeKind.Interior },
            new[] { GraphPathEdgeKind.Exterior }
        })
        foreach (var edge in edges)
        {
            if (!kinds.Contains(edge.Kind)) continue;
            var (cp1, cp2) = edge.ControlPoints;
            output.Append("<!-- ").Append(index).Append(": "); CurveDefinition(output, edge.StartPoint, cp1, cp2, edge.EndPoint); output.Append(" -->\n");
            var color = edge.Kind switch
            {
                GraphPathEdgeKind.Uncategorised => "yellow", GraphPathEdgeKind.Visited => "red",
                GraphPathEdgeKind.Exterior => "blue", GraphPathEdgeKind.Interior => "green",
                _ => throw new ArgumentOutOfRangeException()
            };
            WriteSvgCurve(output, edge.StartPoint, cp1, cp2, edge.EndPoint, min, scale, color);
            var end = Scale(edge.EndPoint, min, scale);
            output.Append("<circle cx=\"").Append(F(end.X)).Append("\" cy=\"").Append(F(end.Y)).Append("\" r=\"1.0\" fill=\"transparent\" stroke=\"magenta\" />\n")
                .Append("<text style=\"font-size: 8pt\" dx=\"").Append(F(end.X + 4d)).Append("\" dy=\"").Append(F(end.Y + 8d)).Append("\">")
                .Append(edge.EndPointIndex).Append(" &lt;- ").Append(edge.StartPointIndex).Append(" - ").Append(index).Append("</text>\n");
            index++;
        }

        foreach (var (rayStart, rayEnd) in rays)
        {
            output.Append("<!-- Ray (Coord2("); Point(output, rayStart); output.Append("), Coord2("); Point(output, rayEnd); output.Append(")) -->\n");
            var collisions = path.RayCollisions(rayStart, rayEnd);
            output.Append("<!-- ").Append(collisions.Count).Append(" collisions -->");
            var p1 = Scale(rayStart, min, scale);
            var p2 = Scale(rayEnd, min, scale);
            var direction = p2 - p1;
            p1 -= direction * 1000d;
            p2 += direction * 1000d;
            output.Append("<path d=\"M ").Append(F(p1.X)).Append(' ').Append(F(p1.Y)).Append(" L ").Append(F(p2.X)).Append(' ').Append(F(p2.Y))
                .Append("\" fill=\"transparent\" stroke-width=\"1\" stroke=\"red\" />\n");
            direction = p2 - p1;
            var crossingCount = 0;
            var collisionNumber = 0;
            foreach (var (collision, t, _, position) in collisions)
            {
                var edge = path.GetEdge(collision.Edge);
                var side = RustFloatMath.SignumAsInt(CoordinateOperations.Dot(direction, edge.ToCurve().NormalAtPos(t)));
                if (edge.Label.Direction == PathDirection.Anticlockwise) side = -side;
                crossingCount += side;
                collisionNumber++;
                var (cp1, cp2) = edge.ControlPoints;
                output.Append("<!-- Collision ").Append(collisionNumber).Append(" (").Append(edge.Label.Number).Append("): ");
                CurveDefinition(output, edge.StartPoint, cp1, cp2, edge.EndPoint); output.Append(" -->\n");
                WriteSvgCurve(output, edge.StartPoint, cp1, cp2, edge.EndPoint, min, scale, "cyan");
                var hit = Scale(position, min, scale);
                output.Append("<circle cx=\"").Append(F(hit.X)).Append("\" cy=\"").Append(F(hit.Y)).Append("\" r=\"1.0\" fill=\"transparent\" stroke=\"red\" />\n")
                    .Append("<text style=\"font-size: 6pt\" dx=\"").Append(F(hit.X + 2d)).Append("\" dy=\"").Append(F(hit.Y + 3d)).Append("\">")
                    .Append(collisionNumber).Append(": C").Append(crossingCount).Append(" (").Append(side).Append(")</text>\n");
            }
        }
        return output.ToString();
    }

    private static TPoint Scale<TPoint>(TPoint point, TPoint origin, double scale) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => (point - origin) * scale;
    private static string F(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    private static void Point<TPoint>(StringBuilder output, TPoint point) where TPoint : struct, ICoordinate2D<TPoint>
        => output.Append(F(point.X)).Append(", ").Append(F(point.Y));
    private static void CurveDefinition<TPoint>(StringBuilder output, TPoint start, TPoint cp1, TPoint cp2, TPoint end)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        output.Append("Curve::from_points(Coord2("); Point(output, start); output.Append("), (Coord2("); Point(output, cp1);
        output.Append("), Coord2("); Point(output, cp2); output.Append(")), Coord2("); Point(output, end); output.Append("))");
    }
    private static void WriteSvgCurve<TPoint>(StringBuilder output, TPoint start, TPoint cp1, TPoint cp2, TPoint end, TPoint origin, double scale, string color)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        start = Scale(start, origin, scale); cp1 = Scale(cp1, origin, scale); cp2 = Scale(cp2, origin, scale); end = Scale(end, origin, scale);
        output.Append("<path d=\"M ").Append(F(start.X)).Append(' ').Append(F(start.Y)).Append(" C ").Append(F(cp1.X)).Append(' ').Append(F(cp1.Y))
            .Append(", ").Append(F(cp2.X)).Append(' ').Append(F(cp2.Y)).Append(", ").Append(F(end.X)).Append(' ').Append(F(end.Y))
            .Append("\" fill=\"transparent\" stroke-width=\"1\" stroke=\"").Append(color).Append("\" />\n");
    }
}
