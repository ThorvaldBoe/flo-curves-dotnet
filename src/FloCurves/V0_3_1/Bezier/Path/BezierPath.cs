using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier.Path;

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
    public IEnumerable<PathSegment<TPoint>> GetSegments() => segments;

    public static BezierPath<TPoint> FromPoints(TPoint startPoint, IEnumerable<PathSegment<TPoint>> segments)
        => new(startPoint, segments);

    public static BezierPath<TPoint> FromPath<TPath>(TPath path) where TPath : IBezierPath<TPoint>
        => new(path.StartPoint, path.GetSegments());

    public BezierPath<TPoint> Clone() => new(StartPoint, segments);

    public Curve<TPoint>[] ToCurves()
        => ToCurves<Curve<TPoint>>();

    public TCurve[] ToCurves<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => BezierPathConversions.ToCurves<TPoint, TCurve>(this).ToArray();

    public (TPoint Min, TPoint Max) BoundingBox()
    {
        var bounds = BoundingBox<Bounds<TPoint>>();
        return (bounds.Min, bounds.Max);
    }

    public TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
        => BezierPathConversions.BoundingBox<TPoint, TBounds>(this);
    /// <summary>Returns the control-hull bounds, which contain the path but may be loose.</summary>
    public (TPoint Min, TPoint Max) FastBoundingBox()
    {
        var bounds = FastBoundingBox<Bounds<TPoint>>();
        return (bounds.Min, bounds.Max);
    }

    public TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
        => BezierPathConversions.FastBoundingBox<TPoint, TBounds>(this);
    public BezierPath<TPoint> Reversed()
    {
        if (segments.Count == 0) return new(StartPoint, Array.Empty<PathSegment<TPoint>>());
        var reversed = new PathSegment<TPoint>[segments.Count];
        for (var index = 0; index < segments.Count; index++)
        {
            var sourceIndex = segments.Count - 1 - index;
            var oldEnd = sourceIndex == 0 ? StartPoint : segments[sourceIndex - 1].EndPoint;
            var segment = segments[sourceIndex];
            reversed[index] = new(segment.Control2, segment.Control1, oldEnd);
        }
        // Preserve the 0.3.1 source behavior: reversal keeps the original start point, even for open paths.
        return new(StartPoint, reversed);
    }

    public TPath Reversed<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => IBezierPathOperations.Reverse<TPoint, TPath>(this);

}

public readonly record struct PathSegment<TPoint>(TPoint Control1, TPoint Control2, TPoint EndPoint);

public interface IBezierPath<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
    TPoint StartPoint { get; }

    /// <summary>Enumerates cubic segments; custom paths can implement this lazily.</summary>
    IEnumerable<PathSegment<TPoint>> GetSegments();

    /// <summary>Materialized compatibility view; streaming paths materialize only when this property is requested.</summary>
    IReadOnlyList<PathSegment<TPoint>> Segments => GetSegments().ToArray();

    TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
        => BezierPathConversions.BoundingBox<TPoint, TBounds>(this);

    TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
        => BezierPathConversions.FastBoundingBox<TPoint, TBounds>(this);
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

}

/// <summary>A path type that can be constructed from a starting point and cubic segments.</summary>
public interface IBezierPathFactory<TSelf, TPoint> : IBezierPath<TSelf, TPoint>
    where TSelf : IBezierPathFactory<TSelf, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    static abstract TSelf FromPoints(TPoint startPoint, IEnumerable<PathSegment<TPoint>> segments);

    static virtual TSelf FromPath(IBezierPath<TPoint> path)
        => TSelf.FromPoints(path.StartPoint, path.GetSegments());
}

internal static class IBezierPathOperations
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
        return TPath.FromPoints(path.StartPoint, reversed);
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
