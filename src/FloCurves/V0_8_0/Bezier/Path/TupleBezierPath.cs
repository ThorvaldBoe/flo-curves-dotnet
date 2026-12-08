using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>
/// Adapts Rust's tuple-backed path representation to the 0.8.0 path interfaces.
/// The cubic list is retained and exposed for the mutable tuple-style workflow.
/// </summary>
public sealed class TupleBezierPath<TPoint> : IBezierPathFactory<TupleBezierPath<TPoint>, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    private List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> cubicSegments;

    public TPoint StartPoint { get; set; }

    /// <summary>The mutable cubic triples corresponding to Rust's tuple path vector.</summary>
    public List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> CubicSegments
    {
        get => cubicSegments;
        set => cubicSegments = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Projects the tuple triples to the shared segment view used by path algorithms.</summary>
    public IReadOnlyList<PathSegment<TPoint>> Segments
        => cubicSegments.Select(segment => new PathSegment<TPoint>(segment.Control1, segment.Control2, segment.EndPoint)).ToArray();

    public IEnumerable<PathSegment<TPoint>> GetSegments()
    {
        foreach (var segment in cubicSegments)
            yield return new PathSegment<TPoint>(segment.Control1, segment.Control2, segment.EndPoint);
    }

    public TupleBezierPath(TPoint startPoint,
        IEnumerable<(TPoint Control1, TPoint Control2, TPoint EndPoint)> segments)
    {
        StartPoint = startPoint;
        cubicSegments = segments.ToList();
    }

    /// <summary>Wraps a tuple path and retains its mutable segment list.</summary>
    public TupleBezierPath((TPoint StartPoint, List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> Segments) path)
    {
        StartPoint = path.StartPoint;
        cubicSegments = path.Segments;
    }

    public static TupleBezierPath<TPoint> FromTuple(
        (TPoint StartPoint, List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> Segments) path)
        => new(path);

    /// <summary>Returns the Rust-shaped tuple, sharing this adapter's mutable segment list.</summary>
    public (TPoint StartPoint, List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> Segments) ToTuple()
        => (StartPoint, cubicSegments);

    public static TupleBezierPath<TPoint> FromPoints(TPoint startPoint,
        IEnumerable<PathSegment<TPoint>> segments)
        => new(startPoint, segments.Select(segment => (segment.Control1, segment.Control2, segment.EndPoint)));

    /// <summary>Creates a tuple-backed path directly from Rust-shaped cubic triples.</summary>
    public static TupleBezierPath<TPoint> FromPoints(TPoint startPoint,
        IEnumerable<(TPoint Control1, TPoint Control2, TPoint EndPoint)> segments)
        => new(startPoint, segments);

    public static TupleBezierPath<TPoint> FromPath(IBezierPath<TPoint> path)
        => FromPoints(path.StartPoint, path.GetSegments());

    public static TupleBezierPath<TPoint> FromConnectedCurves(IEnumerable<Curve<TPoint>> curves)
        => FromPath(BezierPath<TPoint>.FromConnectedCurves(curves));

    public static TupleBezierPath<TPoint> FromConnectedCurves<TCurve>(IEnumerable<TCurve> curves)
        where TCurve : IBezierCurve<TCurve, TPoint>
        => FromPath(BezierPath<TPoint>.FromConnectedCurves(curves));

    /// <summary>Clones the path value and its owned segment vector.</summary>
    public TupleBezierPath<TPoint> Clone()
        => new(StartPoint, cubicSegments.ToList());

    public Curve<TPoint>[] ToCurves()
        => ToCurves<Curve<TPoint>>();

    public TCurve[] ToCurves<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => BezierPathConversions.ToCurves<TPoint, TCurve>(this).ToArray();

    /// <summary>Returns the tight bounds of all curves in this path.</summary>
    public (TPoint Min, TPoint Max) BoundingBox()
    {
        if (cubicSegments.Count == 0) return (TPoint.Origin, TPoint.Origin);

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
        => BezierPathConversions.BoundingBox<TPoint, TBounds>(this);

    /// <summary>Returns the control-hull bounds, which contain the path but may be loose.</summary>
    public (TPoint Min, TPoint Max) FastBoundingBox()
    {
        if (cubicSegments.Count == 0) return (TPoint.Origin, TPoint.Origin);

        var min = StartPoint;
        var max = StartPoint;
        foreach (var segment in cubicSegments)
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
        => BezierPathConversions.FastBoundingBox<TPoint, TBounds>(this);

    public TupleBezierPath<TPoint> Reversed()
        => Reversed<TupleBezierPath<TPoint>>();

    public TPath Reversed<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => IBezierPathOperations.Reverse<TPoint, TPath>(this);

    public TupleBezierPath<TPoint> MapPoints(Func<TPoint, TPoint> map)
        => MapPoints<TupleBezierPath<TPoint>>(map);

    public TPath MapPoints<TPath>(Func<TPoint, TPoint> map)
        where TPath : IBezierPathFactory<TPath, TPoint>
        => TPath.FromPoints(map(StartPoint), cubicSegments.Select(segment =>
            new PathSegment<TPoint>(map(segment.Control1), map(segment.Control2), map(segment.EndPoint))));

    public TupleBezierPath<TPoint> WithOffset(TPoint offset)
        => WithOffset<TupleBezierPath<TPoint>>(offset);

    public TPath WithOffset<TPath>(TPoint offset)
        where TPath : IBezierPathFactory<TPath, TPoint>
        => MapPoints<TPath>(point => point + offset);
}
