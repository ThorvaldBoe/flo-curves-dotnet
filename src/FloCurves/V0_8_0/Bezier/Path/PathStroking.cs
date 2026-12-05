using FloCurves;
using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Line;

namespace FloCurves.V0_8_0.Bezier.Path;

public enum LineJoin { Miter, Round, Bevel }
public enum LineCap { Butt, Round, Square }

/// <summary>Controls the 0.8.0 path thickening algorithm.</summary>
public sealed record StrokeOptions
{
    public double Accuracy { get; init; } = 0.1d;
    public double MinSampleDistance { get; init; } = 0.1d;
    public LineJoin Join { get; init; } = LineJoin.Bevel;
    public LineCap StartCap { get; init; } = LineCap.Butt;
    public LineCap EndCap { get; init; } = LineCap.Butt;
    public bool RemoveInteriorPoints { get; init; }
    public bool Closed { get; init; }

    public StrokeOptions WithAccuracy(double value) => this with { Accuracy = value };
    public StrokeOptions WithMinSampleDistance(double value) => this with { MinSampleDistance = value };
    public StrokeOptions WithJoin(LineJoin value) => this with { Join = value };
    public StrokeOptions WithStartCap(LineCap value) => this with { StartCap = value };
    public StrokeOptions WithEndCap(LineCap value) => this with { EndCap = value };
    public StrokeOptions WithRemoveInteriorPoints() => this with { RemoveInteriorPoints = true };
    public StrokeOptions WithClosed(bool value) => this with { Closed = value };
}

/// <summary>Creates a thickened path using the pinned 0.8.0 subdivision offset behavior.</summary>
public static class PathStroking
{
    private const double VeryClose = 1e-5d;
    private delegate IReadOnlyList<Curve<TPoint>> Join<TPoint>(TPoint center,
        (TPoint Point, TPoint Direction) start, (TPoint Point, TPoint Direction) end, double limit)
        where TPoint : ICoordinate2D<TPoint>;

    public static IReadOnlyList<BezierPath<TPoint>> StrokePath<TPoint>(
        IBezierPath<TPoint> path, double width, StrokeOptions? options = null)
        where TPoint : ICoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        options ??= new StrokeOptions();
        var source = ToCurves(path);
        if (source.Length == 0) return Array.Empty<BezierPath<TPoint>>();

        var halfWidth = width / 2d;
        var join = GetJoin<TPoint>(options.Join);
        var subdivision = new SubdivisionOffsetOptions()
            .WithMinDistance(options.MinSampleDistance)
            .WithMaxError(options.Accuracy)
            .WithMaxDistance(width * 20d);
        (TPoint Point, TPoint Tangent)? start = null;
        var output = new List<Curve<TPoint>>();

        foreach (var curve in source)
            StrokeEdge(ref start, output, curve, subdivision, halfWidth, join);

        if (options.Closed)
        {
            CloseStroke(start, output, source[^1].PointAtPos(1d), width, join);
            if (output.Count > 0)
            {
                var lastPoint = output[^1].EndPoint;
                var endPoint = source[^1].EndPoint + source[^1].Reverse().NormalAtPos(0d).ToUnitVector() * halfWidth;
                AppendLine(output, lastPoint, endPoint);
            }

            (TPoint Point, TPoint Tangent)? innerStart = null;
            foreach (var curve in source.Reverse().Select(curve => curve.Reverse()))
                StrokeEdge(ref innerStart, output, curve, subdivision, halfWidth, join);
            CloseStroke(innerStart, output, source[0].StartPoint, width, join);
            if (start is { } startValue && output.Count > 0)
                AppendLine(output, output[^1].EndPoint, startValue.Point);
        }
        else
        {
            var addedEndCap = false;
            foreach (var curve in source.Reverse().Select(curve => curve.Reverse()))
            {
                if (addedEndCap)
                {
                    StrokeEdge(ref start, output, curve, subdivision, halfWidth, join);
                    continue;
                }

                if (curve.ControlPolygonLength() < VeryClose) continue;
                if (output.Count > 0)
                {
                    var curveStart = curve.PointAtPos(0d) + curve.NormalAtPos(0d).ToUnitVector() * halfWidth;
                    AddEndCap(output, output[^1].EndPoint, curveStart, options.EndCap);
                }
                addedEndCap = true;
                StrokeEdge(ref start, output, curve, subdivision, halfWidth, GetJoin<TPoint>(LineJoin.Bevel));
            }

            if (start is { } startValue && output.Count > 0)
                AddEndCap(output, output[^1].EndPoint, startValue.Point, options.StartCap);
        }

        if (start is not { } initial || output.Count == 0) return Array.Empty<BezierPath<TPoint>>();
        var result = new[] { BezierPath<TPoint>.FromConnectedCurves(output) };
        if (!options.RemoveInteriorPoints) return result;
        return PathBooleanOperations.PathRemoveInteriorPoints(result, options.Accuracy);
    }

    private static Curve<TPoint>[] ToCurves<TPoint>(IBezierPath<TPoint> path)
        where TPoint : ICoordinate2D<TPoint>
    {
        var curves = new Curve<TPoint>[path.Segments.Count];
        var start = path.StartPoint;
        for (var index = 0; index < path.Segments.Count; index++)
        {
            var segment = path.Segments[index];
            curves[index] = Curve<TPoint>.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
            start = segment.EndPoint;
        }
        return curves;
    }

    private static Join<TPoint> GetJoin<TPoint>(LineJoin kind) where TPoint : ICoordinate2D<TPoint>
        => kind switch
        {
            LineJoin.Miter => MiterJoin,
            LineJoin.Round => RoundJoin,
            _ => BevelJoin
        };

    private static IReadOnlyList<Curve<TPoint>> BevelJoin<TPoint>(TPoint _,
        (TPoint Point, TPoint Direction) start, (TPoint Point, TPoint Direction) end, double _limit)
        where TPoint : ICoordinate2D<TPoint> => [Line(start.Point, end.Point)];

    private static IReadOnlyList<Curve<TPoint>> MiterJoin<TPoint>(TPoint center,
        (TPoint Point, TPoint Direction) start, (TPoint Point, TPoint Direction) end, double limit)
        where TPoint : ICoordinate2D<TPoint>
    {
        var startAngle = PositiveAngle(start.Direction - start.Point);
        var endAngle = PositiveAngle(end.Direction - end.Point);
        var angle = startAngle - endAngle;
        if (angle < 0d) angle += 2d * Math.PI;
        if (angle <= Math.PI || !LineOperations.TryRayIntersection(start.Point, start.Direction,
                end.Point, end.Direction, out var intersection))
            return BevelJoin(center, start, end, limit);

        if (start.Point.IsNearTo(intersection, limit)) return [Line(start.Point, intersection), Line(intersection, end.Point)];
        var startVector = (start.Point - start.Direction).ToUnitVector() * limit;
        var endVector = (end.Point - end.Direction).ToUnitVector() * limit;
        var first = start.Point + startVector;
        var last = end.Point + endVector;
        return [Line(start.Point, first), Line(first, last), Line(last, end.Point)];
    }

    private static IReadOnlyList<Curve<TPoint>> RoundJoin<TPoint>(TPoint center,
        (TPoint Point, TPoint Direction) start, (TPoint Point, TPoint Direction) end, double limit)
        where TPoint : ICoordinate2D<TPoint>
    {
        if (start.Point.IsNearTo(end.Point, VeryClose)) return BevelJoin(center, start, end, limit);
        var startTangent = (start.Direction - start.Point).ToUnitVector();
        var endTangent = (end.Point - end.Direction).ToUnitVector();
        var radius = center.DistanceTo(start.Point);
        var dot = Math.Clamp(CoordinateOperations.Dot(startTangent, endTangent), -1d, 1d);
        var ratio = -(4d / 3d) * Math.Tan(Math.Acos(dot) / 4d);
        return [Curve<TPoint>.FromPoints(start.Point,
            (start.Point + startTangent * (radius * ratio), end.Point - endTangent * (radius * ratio)), end.Point)];
    }

    private static double PositiveAngle<TPoint>(TPoint vector) where TPoint : ICoordinate2D<TPoint>
    {
        var angle = Math.Atan2(vector.Y, vector.X);
        return angle >= 0d ? angle : angle + 2d * Math.PI;
    }

    private static void StrokeEdge<TPoint>(ref (TPoint Point, TPoint Tangent)? start,
        List<Curve<TPoint>> output, Curve<TPoint> curve, SubdivisionOffsetOptions options, double width, Join<TPoint> join)
        where TPoint : ICoordinate2D<TPoint>
    {
        var offset = CurveOffset.OffsetLmsSubdivisions(curve, _ => width, _ => 0d, options);
        if (offset is null || offset.Count == 0) return;
        var initial = offset[0];
        var initialPoint = initial.StartPoint;
        var initialTangent = initialPoint + initial.TangentAtPos(0d);
        if (start is { } starting && output.Count > 0)
        {
            var previous = output[^1];
            var lastPoint = previous.EndPoint;
            var lastTangent = lastPoint - previous.TangentAtPos(1d);
            output.AddRange(join(curve.StartPoint, (lastPoint, lastTangent), (initialPoint, initialTangent), width * 4d));
        }
        else start = (initialPoint, initialTangent);
        output.AddRange(offset);
    }

    private static void CloseStroke<TPoint>((TPoint Point, TPoint Tangent)? start,
        List<Curve<TPoint>> output, TPoint center, double width, Join<TPoint> join)
        where TPoint : ICoordinate2D<TPoint>
    {
        if (start is not { } initial || output.Count < 2) return;
        var last = output[^1];
        var lastPoint = last.EndPoint;
        var tangentPoint = lastPoint - last.TangentAtPos(1d);
        output.AddRange(join(center, (lastPoint, tangentPoint), (initial.Point, initial.Tangent), width * 4d));
    }

    private static void AddEndCap<TPoint>(List<Curve<TPoint>> output, TPoint from, TPoint to, LineCap kind)
        where TPoint : ICoordinate2D<TPoint>
    {
        if (from.IsNearTo(to, VeryClose)) return;
        if (kind == LineCap.Butt || output.Count == 0)
        {
            var delta = to - from;
            output.Add(Curve<TPoint>.FromPoints(from,
                (from + delta * (1d / 3d), from + delta * (2d / 3d)), to));
            return;
        }

        var last = output[^1];
        var tangent = last.EndPoint - last.ControlPoints.Control2;
        var diameter = from.DistanceTo(to);
        var radius = diameter / 2d;
        if (kind == LineCap.Square)
        {
            var direction = tangent.ToUnitVector();
            var p1 = from + direction * radius;
            var p2 = to + direction * radius;
            AppendLine(output, from, p1);
            AppendLine(output, p1, p2);
            AppendLine(output, p2, to);
            return;
        }

        var center = TPoint.FromComponents([(from.X + to.X) / 2d, (from.Y + to.Y) / 2d]);
        var startAngle = Math.Atan2(-tangent.Y, tangent.X);
        foreach (var (a, b) in new[] { (startAngle, startAngle + Math.PI / 2d),
                     (startAngle + Math.PI / 2d, startAngle + Math.PI) })
        {
            var points = CircularArcGeometry.ToBezier(center, radius, a, b);
            output.Add(Curve<TPoint>.FromPoints(points.StartPoint, (points.Control1, points.Control2), points.EndPoint));
        }
    }

    private static Curve<TPoint> Line<TPoint>(TPoint start, TPoint end) where TPoint : ICoordinate2D<TPoint>
    {
        var delta = end - start;
        return Curve<TPoint>.FromPoints(start,
            (start + delta * 0.3333d, start + delta * 0.6666d), end);
    }

    private static void AppendLine<TPoint>(List<Curve<TPoint>> output, TPoint start, TPoint end)
        where TPoint : ICoordinate2D<TPoint> => output.Add(Line(start, end));
}
