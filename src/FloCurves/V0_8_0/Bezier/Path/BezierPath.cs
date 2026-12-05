using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>A sequence of cubic Bézier segments with an explicit starting point.</summary>
public sealed class BezierPath<TPoint> : IBezierPath<TPoint> where TPoint : ICoordinate<TPoint>
{
    private readonly IReadOnlyList<PathSegment<TPoint>> segments;

    private BezierPath(TPoint startPoint, IEnumerable<PathSegment<TPoint>> segments)
    {
        StartPoint = startPoint;
        this.segments = Array.AsReadOnly(segments.ToArray());
    }

    public TPoint StartPoint { get; }
    public IReadOnlyList<PathSegment<TPoint>> Segments => segments;

    public static BezierPath<TPoint> FromPoints(TPoint startPoint, IEnumerable<PathSegment<TPoint>> segments)
        => new(startPoint, segments);

    public static BezierPath<TPoint> FromPath<TPath>(TPath path) where TPath : IBezierPath<TPoint>
        => new(path.StartPoint, path.Segments);

    /// <summary>Build a path from curves, using only the first curve's start point.</summary>
    public static BezierPath<TPoint> FromConnectedCurves(IEnumerable<Curve<TPoint>> curves)
    {
        using var enumerator = curves.GetEnumerator();
        if (!enumerator.MoveNext()) return new(TPoint.Origin, Array.Empty<PathSegment<TPoint>>());
        var first = enumerator.Current;
        var segments = new List<PathSegment<TPoint>>
        {
            new(first.ControlPoints.Control1, first.ControlPoints.Control2, first.EndPoint)
        };
        while (enumerator.MoveNext())
        {
            var curve = enumerator.Current;
            segments.Add(new(curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));
        }
        return new(first.StartPoint, segments);
    }

    public Curve<TPoint>[] ToCurves()
    {
        var curves = new Curve<TPoint>[segments.Count];
        var start = StartPoint;
        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            curves[index] = Curve<TPoint>.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
            start = segment.EndPoint;
        }
        return curves;
    }

    public (TPoint Min, TPoint Max) BoundingBox()
    {
        if (segments.Count == 0) return (TPoint.Origin, TPoint.Origin);
        var curves = ToCurves();
        var first = curves[0].BoundingBox();
        var min = first.Min;
        var max = first.Max;
        foreach (var curve in curves.Skip(1))
        {
            var bounds = curve.BoundingBox();
            min = TPoint.FromSmallestComponents(min, bounds.Min);
            max = TPoint.FromBiggestComponents(max, bounds.Max);
        }
        return (min, max);
    }

    /// <summary>Returns the control-hull bounds, which contain the path but may be loose.</summary>
    public (TPoint Min, TPoint Max) FastBoundingBox()
    {
        if (segments.Count == 0) return (TPoint.Origin, TPoint.Origin);
        var min = StartPoint;
        var max = StartPoint;
        foreach (var segment in segments)
        {
            min = TPoint.FromSmallestComponents(min, segment.Control1);
            min = TPoint.FromSmallestComponents(min, segment.Control2);
            min = TPoint.FromSmallestComponents(min, segment.EndPoint);
            max = TPoint.FromBiggestComponents(max, segment.Control1);
            max = TPoint.FromBiggestComponents(max, segment.Control2);
            max = TPoint.FromBiggestComponents(max, segment.EndPoint);
        }
        return (min, max);
    }

    public BezierPath<TPoint> Reversed()
    {
        if (segments.Count == 0) return new(StartPoint, Array.Empty<PathSegment<TPoint>>());
        var reversed = new PathSegment<TPoint>[segments.Count];
        var start = StartPoint;
        for (var index = 0; index < segments.Count; index++)
            start = segments[index].EndPoint;
        var newStart = start;
        for (var index = 0; index < segments.Count; index++)
        {
            var sourceIndex = segments.Count - 1 - index;
            var oldEnd = sourceIndex == 0 ? StartPoint : segments[sourceIndex - 1].EndPoint;
            var segment = segments[sourceIndex];
            reversed[index] = new(segment.Control2, segment.Control1, oldEnd);
        }
        return new(newStart, reversed);
    }

    public BezierPath<TPoint> MapPoints(Func<TPoint, TPoint> map)
        => new(map(StartPoint), segments.Select(segment => new PathSegment<TPoint>(map(segment.Control1), map(segment.Control2), map(segment.EndPoint))));

    public BezierPath<TPoint> WithOffset(TPoint offset)
        => MapPoints(point => point + offset);
}

public readonly record struct PathSegment<TPoint>(TPoint Control1, TPoint Control2, TPoint EndPoint);

public interface IBezierPath<TPoint> where TPoint : ICoordinate<TPoint>
{
    TPoint StartPoint { get; }
    IReadOnlyList<PathSegment<TPoint>> Segments { get; }
}

/// <summary>Fluent constructor for line and cubic segments.</summary>
public sealed class BezierPathBuilder<TPoint> where TPoint : ICoordinate<TPoint>
{
    private readonly TPoint startPoint;
    private readonly List<PathSegment<TPoint>> segments = new();

    private BezierPathBuilder(TPoint startPoint) => this.startPoint = startPoint;

    public static BezierPathBuilder<TPoint> Start(TPoint startPoint) => new(startPoint);

    public BezierPathBuilder<TPoint> LineTo(TPoint point)
    {
        var previous = segments.Count == 0 ? startPoint : segments[^1].EndPoint;
        var distance = point - previous;
        segments.Add(new(point - distance * 0.6666d, point - distance * 0.3333d, point));
        return this;
    }

    public BezierPathBuilder<TPoint> CurveTo((TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint)
    {
        segments.Add(new(controlPoints.Control1, controlPoints.Control2, endPoint));
        return this;
    }

    public BezierPath<TPoint> Build() => BezierPath<TPoint>.FromPoints(startPoint, segments);
}
