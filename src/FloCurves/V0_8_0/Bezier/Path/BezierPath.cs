using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>A sequence of cubic Bézier segments with an explicit starting point.</summary>
public sealed class BezierPath<TPoint> : IBezierPathFactory<BezierPath<TPoint>, TPoint> where TPoint : struct, ICoordinate<TPoint>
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
        => new(path.StartPoint, path.GetSegments());

    public BezierPath<TPoint> Clone() => new(StartPoint, segments);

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

    public static BezierPath<TPoint> FromConnectedCurves<TCurve>(IEnumerable<TCurve> curves)
        where TCurve : IBezierCurve<TCurve, TPoint>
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
        => ToCurves<Curve<TPoint>>();

    public TCurve[] ToCurves<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => BezierPathConversions.ToCurves<TPoint, TCurve>(this).ToArray();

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

    public TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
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

    public TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = FastBoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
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

    public TPath Reversed<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => IBezierPathOperations.Reverse<TPoint, TPath>(this);

    public BezierPath<TPoint> MapPoints(Func<TPoint, TPoint> map)
        => MapPoints<BezierPath<TPoint>>(map);

    public TPath MapPoints<TPath>(Func<TPoint, TPoint> map) where TPath : IBezierPathFactory<TPath, TPoint>
        => TPath.FromPoints(map(StartPoint), segments.Select(segment => new PathSegment<TPoint>(map(segment.Control1), map(segment.Control2), map(segment.EndPoint))));

    public BezierPath<TPoint> WithOffset(TPoint offset)
        => WithOffset<BezierPath<TPoint>>(offset);

    public TPath WithOffset<TPath>(TPoint offset) where TPath : IBezierPathFactory<TPath, TPoint>
        => MapPoints<TPath>(point => point + offset);
}

public readonly record struct PathSegment<TPoint>(TPoint Control1, TPoint Control2, TPoint EndPoint);

public interface IBezierPath<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
    TPoint StartPoint { get; }

    /// <summary>Enumerates cubic segments; custom paths can implement this lazily.</summary>
    IEnumerable<PathSegment<TPoint>> GetSegments() => Segments;

    /// <summary>Materialized compatibility view; streaming paths materialize only when this property is requested.</summary>
    IReadOnlyList<PathSegment<TPoint>> Segments => GetSegments().ToArray();

    TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BezierPath<TPoint>.FromPath(this).BoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BezierPath<TPoint>.FromPath(this).FastBoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }
}

/// <summary>Self-typed path operations shared by Rust's BezierPath trait.</summary>
public interface IBezierPath<TSelf, TPoint> : IBezierPath<TPoint>
    where TSelf : IBezierPath<TSelf, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    TSelf Clone();

    TCurve[] ToCurves<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => BezierPathConversions.ToCurves<TPoint, TCurve>((IBezierPath<TPoint>)this).ToArray();

    TPath Reversed<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => IBezierPathOperations.Reverse<TPoint, TPath>(this);

    TPath MapPoints<TPath>(Func<TPoint, TPoint> map) where TPath : IBezierPathFactory<TPath, TPoint>
        => TPath.FromPoints(map(StartPoint), GetSegments().Select(segment => new PathSegment<TPoint>(map(segment.Control1), map(segment.Control2), map(segment.EndPoint))));

    TPath WithOffset<TPath>(TPoint offset) where TPath : IBezierPathFactory<TPath, TPoint>
        => MapPoints<TPath>(point => point + offset);
}

/// <summary>A path type that can be constructed from a starting point and cubic segments.</summary>
public interface IBezierPathFactory<TSelf, TPoint> : IBezierPath<TSelf, TPoint>
    where TSelf : IBezierPathFactory<TSelf, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    static abstract TSelf FromPoints(TPoint startPoint, IEnumerable<PathSegment<TPoint>> segments);

    static virtual TSelf FromPath(IBezierPath<TPoint> path)
        => TSelf.FromPoints(path.StartPoint, path.GetSegments());

    /// <summary>Builds a path from built-in cubic curves; arbitrary curve types can use <see cref="PathFactoryOperations.FromConnectedCurves{TPath, TCurve, TPoint}"/>.</summary>
    static virtual TSelf FromConnectedCurves(IEnumerable<FloCurves.V0_8_0.Bezier.Curve<TPoint>> curves)
    {
        ArgumentNullException.ThrowIfNull(curves);
        using var enumerator = curves.GetEnumerator();
        if (!enumerator.MoveNext())
            return TSelf.FromPoints(TPoint.Origin, Array.Empty<PathSegment<TPoint>>());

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
        return TSelf.FromPoints(first.StartPoint, segments);
    }
}

/// <summary>Generic path-factory operations that construct caller-selected path types.</summary>
public static class PathFactoryOperations
{
    public static TPath FromConnectedCurves<TPath, TCurve, TPoint>(IEnumerable<TCurve> curves)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        where TCurve : IBezierCurve<TCurve, TPoint>
    {
        ArgumentNullException.ThrowIfNull(curves);
        using var enumerator = curves.GetEnumerator();
        if (!enumerator.MoveNext())
            return TPath.FromPoints(TPoint.Origin, Array.Empty<PathSegment<TPoint>>());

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

        return TPath.FromPoints(first.StartPoint, segments);
    }
}

public static class IBezierPathOperations
{
    public static TPath Reverse<TPoint, TPath>(IBezierPath<TPoint> path)
        where TPoint : struct, ICoordinate<TPoint>
        where TPath : IBezierPathFactory<TPath, TPoint>
    {
        var segments = path.GetSegments().ToArray();
        if (segments.Length == 0)
            return TPath.FromPoints(path.StartPoint, Array.Empty<PathSegment<TPoint>>());

        var reversed = new PathSegment<TPoint>[segments.Length];
        for (var index = 0; index < segments.Length; index++)
        {
            var sourceIndex = segments.Length - 1 - index;
            var oldEnd = sourceIndex == 0 ? path.StartPoint : segments[sourceIndex - 1].EndPoint;
            var segment = segments[sourceIndex];
            reversed[index] = new(segment.Control2, segment.Control1, oldEnd);
        }
        return TPath.FromPoints(segments[^1].EndPoint, reversed);
    }
}

/// <summary>Fluent constructor for line and cubic segments.</summary>
public sealed class BezierPathBuilder<TPoint> where TPoint : struct, ICoordinate<TPoint>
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

    public TPath Build<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => TPath.FromPoints(startPoint, segments);
}
