using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>
/// A mutable tuple-backed path corresponding to Rust 0.3.1's
/// <c>SimpleBezierPath = (Coord2, Vec&lt;(Coord2, Coord2, Coord2)&gt;)</c>.
/// </summary>
public sealed class TupleBezierPath<TPoint> : IBezierPathFactory<TupleBezierPath<TPoint>, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    private List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> points;
    private readonly SegmentListView segments;

    public TPoint StartPoint { get; set; }

    /// <summary>The mutable cubic controls and end points, matching the Rust tuple's vector field.</summary>
    public List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> Points
    {
        get => points;
        set => points = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>A live read-only projection used by the versioned generic path APIs.</summary>
    public IReadOnlyList<PathSegment<TPoint>> Segments => segments;

    public TupleBezierPath(TPoint startPoint, List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> points)
    {
        StartPoint = startPoint;
        this.points = points ?? throw new ArgumentNullException(nameof(points));
        segments = new SegmentListView(this);
    }

    public TupleBezierPath(TPoint startPoint, IEnumerable<(TPoint Control1, TPoint Control2, TPoint EndPoint)> points)
        : this(startPoint, points?.ToList() ?? throw new ArgumentNullException(nameof(points)))
    {
    }

    public static TupleBezierPath<TPoint> FromTuple(
        (TPoint StartPoint, List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> Points) tuple)
        => new(tuple.StartPoint, tuple.Points);

    public (TPoint StartPoint, List<(TPoint Control1, TPoint Control2, TPoint EndPoint)> Points) ToTuple()
        => (StartPoint, Points);

    public static TupleBezierPath<TPoint> FromPoints(TPoint startPoint, IEnumerable<PathSegment<TPoint>> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);
        return new TupleBezierPath<TPoint>(startPoint,
            segments.Select(segment => (segment.Control1, segment.Control2, segment.EndPoint)).ToList());
    }

    public static TupleBezierPath<TPoint> FromPath<TPath>(TPath path)
        where TPath : IBezierPath<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        return FromPoints(path.StartPoint, path.GetSegments());
    }

    public static TupleBezierPath<TPoint> FromConnectedCurves(IEnumerable<Curve<TPoint>> curves)
        => FromConnectedCurves<Curve<TPoint>>(curves);

    public static TupleBezierPath<TPoint> FromConnectedCurves<TCurve>(IEnumerable<TCurve> curves)
        where TCurve : IBezierCurve<TCurve, TPoint>
        => PathFactoryOperations.FromConnectedCurves<TupleBezierPath<TPoint>, TCurve, TPoint>(curves);
    public Curve<TPoint>[] ToCurves() => ToCurves<Curve<TPoint>>();

    public TCurve[] ToCurves<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => BezierPathConversions.ToCurves<TPoint, TCurve>(this).ToArray();

    public (TPoint Min, TPoint Max) BoundingBox()
        => BezierPath<TPoint>.FromPath(this).BoundingBox();

    public TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var (min, max) = BoundingBox();
        return TBounds.FromMinMax(min, max);
    }

    public (TPoint Min, TPoint Max) FastBoundingBox()
        => BezierPath<TPoint>.FromPath(this).FastBoundingBox();

    public TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var (min, max) = FastBoundingBox();
        return TBounds.FromMinMax(min, max);
    }

    public TupleBezierPath<TPoint> Reversed()
        => IBezierPathOperations.Reverse<TPoint, TupleBezierPath<TPoint>>(this);

    public TPath Reversed<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => IBezierPathOperations.Reverse<TPoint, TPath>(this);

    /// <summary>Copies the start point and clones the Rust-style segment vector.</summary>
    public TupleBezierPath<TPoint> MapPoints(Func<TPoint, TPoint> map)
        => MapPoints<TupleBezierPath<TPoint>>(map);

    public TPath MapPoints<TPath>(Func<TPoint, TPoint> map)
        where TPath : IBezierPathFactory<TPath, TPoint>
        => TPath.FromPoints(map(StartPoint), Segments.Select(segment =>
            new PathSegment<TPoint>(map(segment.Control1), map(segment.Control2), map(segment.EndPoint))));

    public TupleBezierPath<TPoint> WithOffset(TPoint offset)
        => WithOffset<TupleBezierPath<TPoint>>(offset);

    public TPath WithOffset<TPath>(TPoint offset)
        where TPath : IBezierPathFactory<TPath, TPoint>
        => MapPoints<TPath>(point => point + offset);
    public TupleBezierPath<TPoint> Clone() => new(StartPoint, new List<(TPoint, TPoint, TPoint)>(Points));

    private sealed class SegmentListView(TupleBezierPath<TPoint> owner) : IReadOnlyList<PathSegment<TPoint>>
    {
        public int Count => owner.Points.Count;

        public PathSegment<TPoint> this[int index]
        {
            get
            {
                var (control1, control2, endPoint) = owner.Points[index];
                return new PathSegment<TPoint>(control1, control2, endPoint);
            }
        }

        public IEnumerator<PathSegment<TPoint>> GetEnumerator()
        {
            var snapshot = owner.Points.ToArray();
            foreach (var (control1, control2, endPoint) in snapshot)
                yield return new PathSegment<TPoint>(control1, control2, endPoint);
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
