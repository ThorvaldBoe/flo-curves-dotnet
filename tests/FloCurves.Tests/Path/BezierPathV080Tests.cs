using FloCurves.V0_8_0.Bezier;
using Path080 = FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests.Path;

public class BezierPathV080Tests
{
    [Fact]
    public void FactoryDefaultBuildsConnectedCurvesIntoCustomPathTypes()
    {
        var first = Curve<Coord2>.FromPoints(new(1d, 2d), (new(3d, 4d), new(5d, 6d)), new(7d, 8d));
        var second = Curve<Coord2>.FromPoints(new(7d, 8d), (new(9d, 10d), new(11d, 12d)), new(13d, 14d));

        var path = CreateFromConnectedCurves<RecordingPath>(new[] { first, second });

        Assert.Equal(first.StartPoint, path.StartPoint);
        Assert.Equal(2, path.Segments.Count);
        Assert.Equal(first.ControlPoints.Control1, path.Segments[0].Control1);
        Assert.Equal(second.EndPoint, path.Segments[1].EndPoint);

        var empty = CreateFromConnectedCurves<RecordingPath>(Array.Empty<Curve<Coord2>>());
        Assert.Equal(Coord2.Origin, empty.StartPoint);
        Assert.Empty(empty.Segments);
    }

    [Fact]
    public void ConvertsPathSegmentsToConnectedCurvesAndEmptyPathToNoCurves()
    {
        var path = Path080.BezierPath<Coord2>.FromPoints(new(10d, 11d), new[]
        {
            new Path080.PathSegment<Coord2>(new(15d, 16d), new(17d, 18d), new(19d, 20d)),
            new Path080.PathSegment<Coord2>(new(21d, 22d), new(23d, 24d), new(25d, 26d))
        });
        var curves = path.ToCurves();
        Assert.Equal(2, curves.Length);
        Assert.Equal(new Coord2(10d, 11d), curves[0].StartPoint);
        Assert.Equal(new Coord2(15d, 16d), curves[0].ControlPoints.Control1);
        Assert.Equal(new Coord2(17d, 18d), curves[0].ControlPoints.Control2);
        Assert.Equal(new Coord2(19d, 20d), curves[0].EndPoint);
        Assert.Equal(new Coord2(19d, 20d), curves[1].StartPoint);
        Assert.Equal(new Coord2(21d, 22d), curves[1].ControlPoints.Control1);
        Assert.Equal(new Coord2(23d, 24d), curves[1].ControlPoints.Control2);
        Assert.Equal(new Coord2(25d, 26d), curves[1].EndPoint);
        Assert.Equal(path.StartPoint, Path080.BezierPath<Coord2>.FromPath(path).StartPoint);
        Assert.Empty(Path080.BezierPath<Coord2>.FromConnectedCurves(Array.Empty<FloCurves.V0_8_0.Bezier.Curve<Coord2>>()).Segments);
        Assert.Empty(Path080.BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<Path080.PathSegment<Coord2>>()).ToCurves());
        Assert.Empty(Path080.BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<Path080.PathSegment<Coord2>>()).Reversed().Segments);
    }

    [Fact]
    public void ReversesClosedAndOpenPathsAndSwapsControlPointOrder()
    {
        var closed = Path080.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var reversedClosed = closed.Reversed();
        Assert.Equal(new Coord2(1d, 1d), reversedClosed.StartPoint);
        Assert.Equal(new[] { new Coord2(5d, 1d), new Coord2(5d, 5d), new Coord2(1d, 5d), new Coord2(1d, 1d) },
            reversedClosed.Segments.Select(segment => segment.EndPoint));

        var open = Path080.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).Build();
        var reversedOpen = open.Reversed();
        Assert.Equal(new Coord2(5d, 1d), reversedOpen.StartPoint);
        Assert.Equal(new[] { new Coord2(5d, 5d), new Coord2(1d, 5d), new Coord2(1d, 1d) },
            reversedOpen.Segments.Select(segment => segment.EndPoint));

        var cubic = Path080.BezierPath<Coord2>.FromPoints(new(0d, 0d),
            new[] { new Path080.PathSegment<Coord2>(new(1d, 2d), new(3d, 4d), new(5d, 6d)) });
        var reversedCubic = cubic.Reversed();
        Assert.Equal(new Coord2(3d, 4d), reversedCubic.Segments[0].Control1);
        Assert.Equal(new Coord2(1d, 2d), reversedCubic.Segments[0].Control2);
    }

    [Fact]
    public void BuilderCreatesRustCompatibleLineAndCubicSegments()
    {
        var path = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(3d, 0d)).CurveTo((new(4d, 1d), new(5d, 1d)), new(6d, 0d)).Build();
        Assert.Equal(new Coord2(1.0002d, 0d), path.Segments[0].Control1);
        Assert.InRange(Math.Abs(path.Segments[0].Control2.X - 2.0001d), 0d, 1e-12d);
        Assert.Equal(new Coord2(4d, 1d), path.Segments[1].Control1);
        Assert.Equal(new Coord2(5d, 1d), path.Segments[1].Control2);
    }

    [Fact]
    public void CopiesConnectedCurvesAndMapsOrOffsetsEveryPoint()
    {
        var first = FloCurves.V0_8_0.Bezier.Curve<Coord2>.FromPoints(new(1d, 2d), (new(3d, 4d), new(5d, 6d)), new(7d, 8d));
        var second = FloCurves.V0_8_0.Bezier.Curve<Coord2>.FromPoints(new(7d, 8d), (new(9d, 10d), new(11d, 12d)), new(13d, 14d));
        var path = Path080.BezierPath<Coord2>.FromConnectedCurves(new[] { first, second });
        Assert.Equal(first.StartPoint, path.StartPoint);
        Assert.Equal(2, path.Segments.Count);
        Assert.Equal(second.EndPoint, path.Segments[1].EndPoint);

        var offset = path.WithOffset(new Coord2(10d, -2d));
        Assert.Equal(new Coord2(11d, 0d), offset.StartPoint);
        Assert.Equal(new Coord2(23d, 12d), offset.Segments[1].EndPoint);
        var mapped = path.MapPoints(point => point * 2d);
        Assert.Equal(new Coord2(2d, 4d), mapped.StartPoint);
        Assert.Equal(new Coord2(26d, 28d), mapped.Segments[1].EndPoint);
    }

    [Fact]
    public void ConnectedCurveFactoriesUseEachCurvesAllPointsOverride()
    {
        var first = new AllPointsOverrideCurve(
            new(1d, 2d), (new(3d, 4d), new(5d, 6d)), new(7d, 8d),
            (new(101d, 102d), (new(103d, 104d), new(105d, 106d)), new(107d, 108d)));
        var second = new AllPointsOverrideCurve(
            new(7d, 8d), (new(9d, 10d), new(11d, 12d)), new(13d, 14d),
            (new(201d, 202d), (new(203d, 204d), new(205d, 206d)), new(207d, 208d)));
        var curves = new[] { first, second };

        var builtInPath = Path080.BezierPath<Coord2>.FromConnectedCurves<AllPointsOverrideCurve>(curves);
        var customPath = Path080.PathFactoryOperations
            .FromConnectedCurves<RecordingPath, AllPointsOverrideCurve, Coord2>(curves);

        foreach (var path in new FloCurves.V0_8_0.Bezier.Path.IBezierPath<Coord2>[] { builtInPath, customPath })
        {
            Assert.Equal(first.StartPoint, path.StartPoint);
            Assert.Equal(new Path080.PathSegment<Coord2>(new(103d, 104d), new(105d, 106d), new(107d, 108d)), path.Segments[0]);
            Assert.Equal(new Path080.PathSegment<Coord2>(new(203d, 204d), new(205d, 206d), new(207d, 208d)), path.Segments[1]);
        }
    }

    [Fact]
    public void CalculatesExactAndFastBoundsAcrossAllPathSegments()
    {
        var path = Path080.BezierPath<Coord2>.FromPoints(new(0d, 0d), new[]
        {
            new Path080.PathSegment<Coord2>(new(0d, 10d), new(10d, 10d), new(10d, 0d)),
            new Path080.PathSegment<Coord2>(new(20d, 0d), new(25d, 0d), new(25d, -2d))
        });
        var exact = path.BoundingBox();
        Assert.Equal(new Coord2(0d, -2d), exact.Min);
        Assert.InRange(Math.Abs(exact.Max.X - 25d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(exact.Max.Y - 7.5d), 0d, 1e-12d);

        var fast = path.FastBoundingBox();
        Assert.Equal(new Coord2(0d, -2d), fast.Min);
        Assert.Equal(new Coord2(25d, 10d), fast.Max);
    }

    [Fact]
    public void EmptyPathBoundsAreAtTheCoordinateOrigin()
    {
        var path = Path080.BezierPath<Coord2>.FromPoints(new(4d, 5d), Array.Empty<Path080.PathSegment<Coord2>>());
        Assert.Equal((Coord2.Origin, Coord2.Origin), path.BoundingBox());
        Assert.Equal((Coord2.Origin, Coord2.Origin), path.FastBoundingBox());
    }

    [Fact]
    public void CirclePathBoundsMatchPinnedTightAndFastBounds()
    {
        var circle = new FloCurves.V0_8_0.Arc.Circle<Coord2>(new(5d, 5d), 4d).ToPath();

        var exact = circle.BoundingBox();
        Assert.True(exact.Min.DistanceTo(new Coord2(1d, 1d)) < 0.1d);
        Assert.True(exact.Max.DistanceTo(new Coord2(9d, 9d)) < 0.1d);

        var fast = circle.FastBoundingBox();
        Assert.True(fast.Min.X <= 1d);
        Assert.True(fast.Min.Y <= 1d);
        Assert.True(fast.Max.X >= 9d);
        Assert.True(fast.Max.Y >= 9d);
    }

    [Fact]
    public void MatchesPinnedClockwiseAndAnticlockwiseRectangleFixtures()
    {
        var clockwise = Path080.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 1d)).LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).Build();
        var anticlockwise = Path080.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();

        Assert.True(Path080.PathAlgorithms.IsClockwise(clockwise));
        Assert.False(Path080.PathAlgorithms.IsClockwise(anticlockwise));
        Assert.True(Path080.PathAlgorithms.PointsAreClockwise(Array.Empty<Coord2>()));
    }

    [Fact]
    public void FindsPathLineAndPathPathIntersectionsWithSectionParameters()
    {
        var horizontal = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 1d)).LineTo(new(4d, 1d)).Build();
        var vertical = Path080.BezierPathBuilder<Coord2>.Start(new(2d, 0d)).LineTo(new(2d, 2d)).Build();
        var lineHits = Path080.PathAlgorithms.IntersectsLine(horizontal, new(2d, 0d), new(2d, 2d));
        Assert.Single(lineHits);
        Assert.Equal((nuint)0, lineHits[0].SegmentIndex);
        Assert.InRange(lineHits[0].CurveT, 0.49d, 0.51d);
        Assert.InRange(lineHits[0].LineT, 0.49d, 0.51d);

        var pathHits = Path080.PathAlgorithms.IntersectsPath(horizontal, vertical, 0.01d);
        Assert.Single(pathHits);
        Assert.Equal((nuint)0, pathHits[0].First.SegmentIndex);
        Assert.Equal((nuint)0, pathHits[0].Second.SegmentIndex);
        var firstPoint = horizontal.ToCurves()[0].PointAtPos(pathHits[0].First.CurveT);
        var secondPoint = vertical.ToCurves()[0].PointAtPos(pathHits[0].Second.CurveT);
        Assert.InRange(firstPoint.DistanceTo(secondPoint), 0d, 0.01d);
    }

    [Fact]
    public void PathPathIntersectionsRetainBothSidesOfSharedVertexTies()
    {
        var first = Path080.BezierPathBuilder<Coord2>.Start(new(-2d, 1d))
            .LineTo(new(2d, 1d)).LineTo(new(2d, 3d)).LineTo(new(-2d, 3d)).Build();
        var second = Path080.BezierPathBuilder<Coord2>.Start(new(2d, 0d))
            .LineTo(new(2d, 4d)).Build();

        var hits = Path080.PathAlgorithms.IntersectsPath(first, second, 0.01d)
            .OrderBy(hit => hit.First.SegmentIndex)
            .ThenBy(hit => hit.First.CurveT)
            .ToArray();

        var expected = new[]
        {
            ((nuint)0, 1d, (nuint)0, 0.24996718975594123d),
            ((nuint)1, 0d, (nuint)0, 0.24996718975592971d),
            ((nuint)1, 1d, (nuint)0, 0.74997656059556639d),
            ((nuint)2, 0d, (nuint)0, 0.74997656059557793d)
        };

        Assert.Equal(expected.Length, hits.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            Assert.Equal(expected[index].Item1, hits[index].First.SegmentIndex);
            Assert.InRange(Math.Abs(expected[index].Item2 - hits[index].First.CurveT), 0d, 1e-8d);
            Assert.Equal(expected[index].Item3, hits[index].Second.SegmentIndex);
            Assert.InRange(Math.Abs(expected[index].Item4 - hits[index].Second.CurveT), 0d, 1e-8d);
            var firstPoint = first.ToCurves()[checked((int)hits[index].First.SegmentIndex)].PointAtPos(hits[index].First.CurveT);
            var secondPoint = second.ToCurves()[checked((int)hits[index].Second.SegmentIndex)].PointAtPos(hits[index].Second.CurveT);
            Assert.InRange(firstPoint.DistanceTo(secondPoint), 0d, 0.01d);
        }
    }

    [Fact]
    public void ContainsInteriorPointsButExcludesSquareEdgesAndOutsidePoints()
    {
        var square = Path080.BezierPathBuilder<Coord2>.Start(new(1d, 2d))
            .LineTo(new(9d, 2d)).LineTo(new(9d, 8d)).LineTo(new(1d, 8d)).LineTo(new(1d, 2d)).Build();
        Assert.True(Path080.PathAlgorithms.ContainsPoint(square, new(5d, 5d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(square, new(3d, 4d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(square, new(1.001d, 2.001d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(square, new(8.999d, 2.001d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(square, new(1.001d, 7.999d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(square, new(8.999d, 7.999d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(square, new(5d, 2d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(square, new(1d, 4d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(square, new(5d, 20d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(square, new(5d, -5d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(square, new(20d, 5d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(square, new(3d, 20d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(square, new(-5d, 5d)));
    }

    [Fact]
    public void ContainsPointsInCubicCircleApproximationAndRejectsExteriorPoints()
    {
        const double handle = 2.2091389993231738d;
        var circle = Path080.BezierPath<Coord2>.FromPoints(new(9d, 5d), new[]
        {
            new Path080.PathSegment<Coord2>(new(9d, 5d + handle), new(5d + handle, 9d), new(5d, 9d)),
            new Path080.PathSegment<Coord2>(new(5d - handle, 9d), new(1d, 5d + handle), new(1d, 5d)),
            new Path080.PathSegment<Coord2>(new(1d, 5d - handle), new(5d - handle, 1d), new(5d, 1d)),
            new Path080.PathSegment<Coord2>(new(5d + handle, 1d), new(9d, 5d - handle), new(9d, 5d))
        });
        Assert.True(Path080.PathAlgorithms.ContainsPoint(circle, new(5d, 5d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(circle, new(3d, 4d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(circle, new(7.5d, 7.5d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(circle, new(2.5d, 7.5d)));
        foreach (var point in new[]
        {
            new Coord2(8.8d, 5d), new(8.9d, 5d), new(8.99d, 5d), new(8.999d, 5d),
            new(5d, 8.8d), new(5d, 8.9d), new(5d, 8.99d), new(5d, 8.999d),
            new(1.2d, 5d), new(1.1d, 5d), new(1.01d, 5d),
            new(5d, 1.2d), new(5d, 1.1d), new(5d, 1.01d)
        })
            Assert.True(Path080.PathAlgorithms.ContainsPoint(circle, point), $"Expected {point} to be inside the pinned near-edge region.");
        Assert.False(Path080.PathAlgorithms.ContainsPoint(circle, new(8.5d, 8.5d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(circle, new(1.4d, 1.5d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(circle, new(1.5d, 1.5d)));
    }

    [Fact]
    public void HandlesBothLobesOfASelfCrossingFigureEight()
    {
        var figureEight = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(-2d, 2d)).LineTo(new(-4d, 0d)).LineTo(new(-2d, -2d)).LineTo(new(0d, 0d))
            .LineTo(new(2d, 2d)).LineTo(new(4d, 0d)).LineTo(new(2d, -2d)).LineTo(new(0d, 0d)).Build();
        Assert.True(Path080.PathAlgorithms.ContainsPoint(figureEight, new(-2d, 0d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(figureEight, new(2d, 0d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(figureEight, new(0d, 3d)));
    }

    [Fact]
    public void HandlesContainmentRayCollinearWithAPathEdge()
    {
        var triangle = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(2d, 2d)).LineTo(new(4d, 4d)).LineTo(new(0d, 4d)).LineTo(new(0d, 0d)).Build();
        Assert.True(Path080.PathAlgorithms.ContainsPoint(triangle, new(1d, 3d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(triangle, new(2d, 2d)));
    }

    [Fact]
    public void ContainsBothArmsOfAnIrregularConcavePathButExcludesItsNotch()
    {
        var concave = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(6d, 0d)).LineTo(new(5d, 2d)).LineTo(new(2d, 2d))
            .LineTo(new(1d, 6d)).LineTo(new(0d, 5d)).LineTo(new(0d, 0d)).Build();

        Assert.True(Path080.PathAlgorithms.ContainsPoint(concave, new(4d, 1d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(concave, new(0.5d, 4d)));
        Assert.True(Path080.PathAlgorithms.ContainsPoint(concave, new(0.5d, 0.5d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(concave, new(4d, 4d)));
        Assert.False(Path080.PathAlgorithms.ContainsPoint(concave, new(5d, 5d)));
    }

    [Fact]
    public void FindsClosestPointAcrossPathSectionsAndPreservesEmptyPathResult()
    {
        var path = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(2d, 0d)).LineTo(new(4d, 0d)).Build();
        var closest = Path080.PathAlgorithms.ClosestPoint(path, new Coord2(3.5d, 2d));
        Assert.Equal((nuint)1, closest.CurveIndex);
        Assert.InRange(closest.T, 0.74d, 0.76d);
        Assert.InRange(Math.Abs(closest.Distance - 2d), 0d, 1e-8d);
        Assert.InRange(closest.Point.DistanceTo(new Coord2(3.5d, 0d)), 0d, 1e-8d);

        var empty = Path080.BezierPath<Coord2>.FromPoints(new(5d, 6d), Array.Empty<Path080.PathSegment<Coord2>>());
        var emptyResult = Path080.PathAlgorithms.ClosestPoint(empty, new Coord2(1d, 2d));
        Assert.Equal((nuint)0, emptyResult.CurveIndex);
        Assert.Equal(0d, emptyResult.T);
        Assert.Equal(Math.Sqrt(double.MaxValue), emptyResult.Distance);
        Assert.Equal(Coord2.Origin, emptyResult.Point);
    }

    [Fact]
    public void PlainInterfacePathMapsAndOffsetsIntoASelectedFactory()
    {
        Path080.IBezierPath<Coord2> path = new PlainPath(new Coord2(1d, 2d),
        [new Path080.PathSegment<Coord2>(new(2d, 3d), new(4d, 5d), new(6d, 7d))]);

        var mapped = path.MapPoints<Path080.TupleBezierPath<Coord2>>(
            point => new Coord2(point.X * 2d, point.Y * 3d));
        Assert.Equal(new Coord2(2d, 6d), mapped.StartPoint);
        Assert.Equal(new Path080.PathSegment<Coord2>(new(4d, 9d), new(8d, 15d), new(12d, 21d)),
            Assert.Single(mapped.Segments));

        var offset = path.WithOffset<Path080.TupleBezierPath<Coord2>>(new(10d, -2d));
        Assert.Equal(new Coord2(11d, 0d), offset.StartPoint);
        Assert.Equal(new Path080.PathSegment<Coord2>(new(12d, 1d), new(14d, 3d), new(16d, 5d)),
            Assert.Single(offset.Segments));
    }

    private static TPath CreateFromConnectedCurves<TPath>(IEnumerable<Curve<Coord2>> curves)
        where TPath : Path080.IBezierPathFactory<TPath, Coord2>
        => TPath.FromConnectedCurves(curves);

    private readonly struct AllPointsOverrideCurve : IBezierCurve<AllPointsOverrideCurve, Coord2>
    {
        private readonly (Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End) allPoints;

        public AllPointsOverrideCurve(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints,
            Coord2 endPoint, (Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End) allPoints)
        {
            StartPoint = startPoint;
            ControlPoints = controlPoints;
            EndPoint = endPoint;
            this.allPoints = allPoints;
        }

        public Coord2 StartPoint { get; }
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; }
        public Coord2 EndPoint { get; }
        public AllPointsOverrideCurve Clone() => this;
        public (Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End) AllPoints() => allPoints;
    }

    private sealed class RecordingPath : Path080.IBezierPathFactory<RecordingPath, Coord2>
    {
        private readonly Path080.BezierPath<Coord2> path;

        private RecordingPath(Path080.BezierPath<Coord2> path) => this.path = path;

        public Coord2 StartPoint => path.StartPoint;
        public IReadOnlyList<Path080.PathSegment<Coord2>> Segments => path.Segments;
        public IEnumerable<Path080.PathSegment<Coord2>> GetSegments() => path.GetSegments();
        public RecordingPath Clone() => new(path.Clone());

        public static RecordingPath FromPoints(Coord2 startPoint, IEnumerable<Path080.PathSegment<Coord2>> segments)
            => new(Path080.BezierPath<Coord2>.FromPoints(startPoint, segments));
    }

    private sealed class PlainPath(Coord2 startPoint, IReadOnlyList<Path080.PathSegment<Coord2>> segments)
        : Path080.IBezierPath<Coord2>
    {
        public Coord2 StartPoint { get; } = startPoint;
        public IEnumerable<Path080.PathSegment<Coord2>> GetSegments() => segments;
    }
}
