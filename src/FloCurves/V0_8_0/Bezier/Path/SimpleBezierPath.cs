using FloCurves.Geometry;
using Coord3 = FloCurves.V0_8_0.Geometry.Coord3;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>The named 2D equivalent of Rust's <c>SimpleBezierPath</c> tuple alias.</summary>
public sealed class SimpleBezierPath : TupleBezierPath<Coord2>, IBezierPathFactory<SimpleBezierPath, Coord2>
{
    public SimpleBezierPath(Coord2 startPoint, IEnumerable<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)> segments)
        : base(startPoint, segments) { }

    public SimpleBezierPath((Coord2 StartPoint, List<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)> Segments) path)
        : base(path) { }

    public new static SimpleBezierPath FromTuple(
        (Coord2 StartPoint, List<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)> Segments) path)
        => new(path);

    public static new SimpleBezierPath FromPoints(Coord2 startPoint, IEnumerable<PathSegment<Coord2>> segments)
        => new(startPoint, segments.Select(segment => (segment.Control1, segment.Control2, segment.EndPoint)));

    public static new SimpleBezierPath FromPoints(Coord2 startPoint,
        IEnumerable<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)> segments)
        => new(startPoint, segments);

    public static new SimpleBezierPath FromPath(IBezierPath<Coord2> path)
        => FromPoints(path.StartPoint, path.GetSegments());

    public static new SimpleBezierPath FromConnectedCurves(IEnumerable<Curve<Coord2>> curves)
        => FromPath(BezierPath<Coord2>.FromConnectedCurves(curves));

    public static new SimpleBezierPath FromConnectedCurves<TCurve>(IEnumerable<TCurve> curves)
        where TCurve : IBezierCurve<TCurve, Coord2>
        => FromPath(BezierPath<Coord2>.FromConnectedCurves(curves));

    public new SimpleBezierPath Clone() => new(StartPoint, CubicSegments.ToList());
    public new SimpleBezierPath Reversed() => Reversed<SimpleBezierPath>();
    public new SimpleBezierPath MapPoints(Func<Coord2, Coord2> map) => MapPoints<SimpleBezierPath>(map);
    public new SimpleBezierPath WithOffset(Coord2 offset) => WithOffset<SimpleBezierPath>(offset);
}

/// <summary>The named 3D equivalent of Rust's <c>SimpleBezierPath3</c> tuple alias.</summary>
public sealed class SimpleBezierPath3 : TupleBezierPath<Coord3>, IBezierPathFactory<SimpleBezierPath3, Coord3>
{
    public SimpleBezierPath3(Coord3 startPoint, IEnumerable<(Coord3 Control1, Coord3 Control2, Coord3 EndPoint)> segments)
        : base(startPoint, segments) { }

    public SimpleBezierPath3((Coord3 StartPoint, List<(Coord3 Control1, Coord3 Control2, Coord3 EndPoint)> Segments) path)
        : base(path) { }

    public new static SimpleBezierPath3 FromTuple(
        (Coord3 StartPoint, List<(Coord3 Control1, Coord3 Control2, Coord3 EndPoint)> Segments) path)
        => new(path);

    public static new SimpleBezierPath3 FromPoints(Coord3 startPoint, IEnumerable<PathSegment<Coord3>> segments)
        => new(startPoint, segments.Select(segment => (segment.Control1, segment.Control2, segment.EndPoint)));

    public static new SimpleBezierPath3 FromPoints(Coord3 startPoint,
        IEnumerable<(Coord3 Control1, Coord3 Control2, Coord3 EndPoint)> segments)
        => new(startPoint, segments);

    public static new SimpleBezierPath3 FromPath(IBezierPath<Coord3> path)
        => FromPoints(path.StartPoint, path.GetSegments());

    public static new SimpleBezierPath3 FromConnectedCurves(IEnumerable<Curve<Coord3>> curves)
        => FromPath(BezierPath<Coord3>.FromConnectedCurves(curves));

    public static new SimpleBezierPath3 FromConnectedCurves<TCurve>(IEnumerable<TCurve> curves)
        where TCurve : IBezierCurve<TCurve, Coord3>
        => FromPath(BezierPath<Coord3>.FromConnectedCurves(curves));

    public new SimpleBezierPath3 Clone() => new(StartPoint, CubicSegments.ToList());
    public new SimpleBezierPath3 Reversed() => Reversed<SimpleBezierPath3>();
    public new SimpleBezierPath3 MapPoints(Func<Coord3, Coord3> map) => MapPoints<SimpleBezierPath3>(map);
    public new SimpleBezierPath3 WithOffset(Coord3 offset) => WithOffset<SimpleBezierPath3>(offset);
}
