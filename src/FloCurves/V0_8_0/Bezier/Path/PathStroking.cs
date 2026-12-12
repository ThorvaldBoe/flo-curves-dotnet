using FloCurves;
using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Line;

namespace FloCurves.V0_8_0.Bezier.Path;

public enum LineJoin { Miter, Round, Bevel }
public enum LineCap { Butt, Round, Square }

/// <summary>Controls the 0.8.0 path thickening algorithm.</summary>
public readonly record struct StrokeOptions
{
    private readonly double accuracy;
    private readonly double minSampleDistance;
    private readonly LineJoin join;
    private readonly LineCap startCap;
    private readonly LineCap endCap;
    private readonly bool removeInteriorPoints;
    private readonly bool initialized;

    internal double Accuracy => initialized ? accuracy : 0.1d;
    internal double MinSampleDistance => initialized ? minSampleDistance : 0.1d;
    internal LineJoin Join => initialized ? join : LineJoin.Bevel;
    internal LineCap StartCap => initialized ? startCap : LineCap.Butt;
    internal LineCap EndCap => initialized ? endCap : LineCap.Butt;
    internal bool RemoveInteriorPoints => initialized && removeInteriorPoints;

    public StrokeOptions()
        => (accuracy, minSampleDistance, join, startCap, endCap, removeInteriorPoints, initialized)
            = (0.1d, 0.1d, LineJoin.Bevel, LineCap.Butt, LineCap.Butt, false, true);

    public bool Equals(StrokeOptions other)
        => Accuracy == other.Accuracy && MinSampleDistance == other.MinSampleDistance
            && Join == other.Join && StartCap == other.StartCap && EndCap == other.EndCap
            && RemoveInteriorPoints == other.RemoveInteriorPoints;

    public override int GetHashCode()
        => HashCode.Combine(Accuracy, MinSampleDistance, Join, StartCap, EndCap, RemoveInteriorPoints);

    /// <summary>Compares fields in Rust's derived <c>PartialOrd</c> order, returning null when a float is unordered.</summary>
    public int? PartialCompareTo(StrokeOptions other)
    {
        var comparison = CompareFloat(Accuracy, other.Accuracy);
        if (comparison is null || comparison != 0) return comparison;
        comparison = CompareFloat(MinSampleDistance, other.MinSampleDistance);
        if (comparison is null || comparison != 0) return comparison;
        comparison = Join.CompareTo(other.Join);
        if (comparison != 0) return comparison;
        comparison = StartCap.CompareTo(other.StartCap);
        if (comparison != 0) return comparison;
        comparison = EndCap.CompareTo(other.EndCap);
        if (comparison != 0) return comparison;
        return RemoveInteriorPoints.CompareTo(other.RemoveInteriorPoints);
    }

    private static int? CompareFloat(double left, double right)
    {
        if (left == right) return 0;
        if (double.IsNaN(left) || double.IsNaN(right)) return null;
        return left < right ? -1 : 1;
    }

    public StrokeOptions WithAccuracy(double value)
        => new(value, MinSampleDistance, Join, StartCap, EndCap, RemoveInteriorPoints);
    public StrokeOptions WithMinSampleDistance(double value)
        => new(Accuracy, value, Join, StartCap, EndCap, RemoveInteriorPoints);
    public StrokeOptions WithJoin(LineJoin value)
        => new(Accuracy, MinSampleDistance, value, StartCap, EndCap, RemoveInteriorPoints);
    public StrokeOptions WithStartCap(LineCap value)
        => new(Accuracy, MinSampleDistance, Join, value, EndCap, RemoveInteriorPoints);
    public StrokeOptions WithEndCap(LineCap value)
        => new(Accuracy, MinSampleDistance, Join, StartCap, value, RemoveInteriorPoints);
    public StrokeOptions WithRemoveInteriorPoints()
        => new(Accuracy, MinSampleDistance, Join, StartCap, EndCap, true);

    private StrokeOptions(double accuracy, double minSampleDistance, LineJoin join, LineCap startCap,
        LineCap endCap, bool removeInteriorPoints)
        => (this.accuracy, this.minSampleDistance, this.join, this.startCap, this.endCap,
            this.removeInteriorPoints, initialized)
            = (accuracy, minSampleDistance, join, startCap, endCap, removeInteriorPoints, true);
}

/// <summary>Creates a thickened path using the pinned 0.8.0 subdivision offset behavior.</summary>
public static partial class PathStroking
{
    private const double VeryClose = 1e-5d;
    private delegate IReadOnlyList<Curve<TPoint>> Join<TPoint>(TPoint center,
        (TPoint Point, TPoint Direction) start, (TPoint Point, TPoint Direction) end, double limit)
        where TPoint : struct, IVectorCoordinate2D<TPoint>;

    public static IReadOnlyList<BezierPath<TPoint>> StrokePath<TPoint>(
        IBezierPath<TPoint> path, double width, StrokeOptions? options = null)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        var resolvedOptions = options ?? new StrokeOptions();
        var source = ToCurves(path);
        if (source.Length == 0) return Array.Empty<BezierPath<TPoint>>();
        if (width < 0d)
            throw new ArgumentOutOfRangeException(nameof(width), width, "Stroke width must be non-negative.");

        var halfWidth = width / 2d;
        var join = GetJoin<TPoint>(resolvedOptions.Join);
        var subdivision = new SubdivisionOffsetOptions()
            .WithMinDistance(resolvedOptions.MinSampleDistance)
            .WithMaxError(resolvedOptions.Accuracy)
            .WithMaxDistance(width * 20d);
        (TPoint Point, TPoint Tangent)? start = null;
        var output = new List<Curve<TPoint>>();

        foreach (var curve in source)
            StrokeEdge(ref start, output, curve, subdivision, halfWidth, join);

        var addedEndCap = false;
        foreach (var curve in source.Reverse().Select(curve => curve.Reverse()))
        {
            if (!addedEndCap)
                addedEndCap = StrokeEdge(ref start, output, curve, subdivision, halfWidth, join);
            else
                StrokeEdge(ref start, output, curve, subdivision, halfWidth, join);
        }

        if (start is not { } initial || output.Count == 0) return Array.Empty<BezierPath<TPoint>>();
        AppendLine(output, output[^1].EndPoint, initial.Point);
        var result = new[] { BezierPath<TPoint>.FromConnectedCurves(output) };
        if (!resolvedOptions.RemoveInteriorPoints) return result;
        return PathBooleanOperations.PathRemoveInteriorPoints(result, resolvedOptions.Accuracy);
    }

    private static Curve<TPoint>[] ToCurves<TPoint>(IBezierPath<TPoint> path)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var segments = path.GetSegments().ToArray();
        var curves = new Curve<TPoint>[segments.Length];
        var start = path.StartPoint;
        for (var index = 0; index < segments.Length; index++)
        {
            var segment = segments[index];
            curves[index] = Curve<TPoint>.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
            start = segment.EndPoint;
        }
        return curves;
    }

    private static Join<TPoint> GetJoin<TPoint>(LineJoin kind) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => kind switch
        {
            LineJoin.Miter => MiterJoin,
            LineJoin.Round => RoundJoin,
            _ => BevelJoin
        };

    private static IReadOnlyList<Curve<TPoint>> BevelJoin<TPoint>(TPoint _,
        (TPoint Point, TPoint Direction) start, (TPoint Point, TPoint Direction) end, double _limit)
        where TPoint : struct, IVectorCoordinate2D<TPoint> => [Line(start.Point, end.Point)];

    private static IReadOnlyList<Curve<TPoint>> MiterJoin<TPoint>(TPoint center,
        (TPoint Point, TPoint Direction) start, (TPoint Point, TPoint Direction) end, double limit)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var startAngle = PositiveAngle(start.Direction - start.Point);
        var endAngle = PositiveAngle(end.Direction - end.Point);
        var angle = startAngle - endAngle;
        if (angle < 0d) angle += 2d * Math.PI;
        if (!(angle > Math.PI) || !LineOperations.TryRayIntersection(start.Point, start.Direction,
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
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (start.Point.IsNearTo(end.Point, VeryClose)) return BevelJoin(center, start, end, limit);
        var startTangent = (start.Point - start.Direction).ToUnitVector();
        var endTangent = (end.Point - end.Direction).ToUnitVector();
        var angle = PositiveAngle(start.Direction - start.Point) - PositiveAngle(end.Direction - end.Point);
        if (angle < 0d) angle += 2d * Math.PI;
        if (!(angle > Math.PI)) return BevelJoin(center, start, end, limit);

        var radius = center.DistanceTo(start.Point);
        var startNormal = TPoint.FromComponents([startTangent.Y, -startTangent.X]);
        var endNormal = TPoint.FromComponents([endTangent.Y, -endTangent.X]);
        var startAngle = Math.Atan2(startNormal.X, startNormal.Y);
        var endAngle = Math.Atan2(endNormal.X, endNormal.Y);
        var arc = new FloCurves.V0_8_0.Arc.Circle<TPoint>(center, radius).Arc(startAngle, endAngle).ToBezierCurve();
        return [arc];
    }

    private static double PositiveAngle<TPoint>(TPoint vector) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var angle = Math.Atan2(vector.Y, vector.X);
        return angle >= 0d ? angle : angle + 2d * Math.PI;
    }

    private static bool StrokeEdge<TPoint>(ref (TPoint Point, TPoint Tangent)? start,
        List<Curve<TPoint>> output, Curve<TPoint> curve, SubdivisionOffsetOptions options, double width, Join<TPoint> join)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var offset = CurveOffset.OffsetLmsSubdivisions(curve, _ => width, _ => 0d, options);
        if (offset is null || offset.Count == 0) return false;
        var initial = offset[0];
        var initialPoint = initial.StartPoint;
        var initialTangent = initial.ControlPoints.Control1;
        if (start is { } starting && output.Count > 0)
        {
            var previous = output[^1];
            var lastPoint = previous.EndPoint;
            var lastTangent = previous.ControlPoints.Control2;
            output.AddRange(join(curve.StartPoint, (lastPoint, lastTangent), (initialPoint, initialTangent), width * 4d));
        }
        else start = (initialPoint, initialTangent);
        output.AddRange(offset);
        return true;
    }

    private static Curve<TPoint> Line<TPoint>(TPoint start, TPoint end) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var delta = end - start;
        return Curve<TPoint>.FromPoints(start,
            (start + delta * 0.3333d, start + delta * 0.6666d), end);
    }

    private static void AppendLine<TPoint>(List<Curve<TPoint>> output, TPoint start, TPoint end)
        where TPoint : struct, IVectorCoordinate2D<TPoint> => output.Add(Line(start, end));
}
