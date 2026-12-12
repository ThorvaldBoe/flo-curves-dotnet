using Bezier031 = FloCurves.V0_3_1.Bezier;
using Path031 = FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests.Path;

public class BezierPathV031Tests
{
    [Fact]
    public void ConvertsPathSegmentsToConnectedCurvesAndEmptyPathToNoCurves()
    {
        var path = Path031.BezierPath<Coord2>.FromPoints(new(10d, 11d), new[]
        {
            new Path031.PathSegment<Coord2>(new(15d, 16d), new(17d, 18d), new(19d, 20d)),
            new Path031.PathSegment<Coord2>(new(21d, 22d), new(23d, 24d), new(25d, 26d))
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
        Assert.Equal(path.StartPoint, Path031.BezierPath<Coord2>.FromPath(path).StartPoint);
        Assert.Empty(Path031.BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<Path031.PathSegment<Coord2>>()).ToCurves());
        Assert.Empty(Path031.BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<Path031.PathSegment<Coord2>>()).Reversed().Segments);
    }

    [Fact]
    public void GenericPathToCurvesUsesRequestedFactoryAndIsLazy()
    {
        var path = new CountingPath(new(10d, 11d), new[]
        {
            new Path031.PathSegment<Coord2>(new(15d, 16d), new(17d, 18d), new(19d, 20d)),
            new Path031.PathSegment<Coord2>(new(21d, 22d), new(23d, 24d), new(25d, 26d))
        });

        var curves = Path031.BezierPathConversions.ToCurves<Coord2, PathFactoryCurve>(path);
        Assert.Equal(0, path.EnumerationCount);

        var output = curves.ToArray();
        Assert.Equal(1, path.EnumerationCount);
        Assert.Equal(2, output.Length);
        Assert.Equal(new Coord2(10d, 11d), output[0].StartPoint);
        Assert.Equal((new Coord2(15d, 16d), new Coord2(17d, 18d)), output[0].ControlPoints);
        Assert.Equal(new Coord2(19d, 20d), output[0].EndPoint);
        Assert.Equal(new Coord2(19d, 20d), output[1].StartPoint);
        Assert.Equal(new Coord2(25d, 26d), output[1].EndPoint);
    }

    [Fact]
    public void V031PathTypesDoNotExposeLaterBaselineOperations()
    {
        var pathType = typeof(Path031.BezierPath<Coord2>);
        var tuplePathType = typeof(Path031.TupleBezierPath<Coord2>);
        var pathInterfaceType = typeof(Path031.IBezierPath<Path031.BezierPath<Coord2>, Coord2>);
        var post031Names = new HashSet<string>(StringComparer.Ordinal)
        {
            "MapPoints", "WithOffset", "FromConnectedCurves"
        };

        foreach (var type in new[] { pathType, tuplePathType, pathInterfaceType })
            Assert.DoesNotContain(type.GetMethods(), method => post031Names.Contains(method.Name));
        Assert.Null(pathType.Assembly.GetType("FloCurves.V0_3_1.Bezier.Path.PathFactoryOperations"));
    }
    [Fact]
    public void ReversesClosedAndOpenPathsAndSwapsControlPointOrder()
    {
        var closed = Path031.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var reversedClosed = closed.Reversed();
        Assert.Equal(new Coord2(1d, 1d), reversedClosed.StartPoint);
        Assert.Equal(new[] { new Coord2(5d, 1d), new Coord2(5d, 5d), new Coord2(1d, 5d), new Coord2(1d, 1d) },
            reversedClosed.Segments.Select(segment => segment.EndPoint));

        var open = Path031.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).Build();
        var reversedOpen = open.Reversed();
        // 0.3.1 keeps the original start point for reversal, even for an open path.
        Assert.Equal(open.StartPoint, reversedOpen.StartPoint);
        Assert.Equal(new[] { new Coord2(5d, 5d), new Coord2(1d, 5d), new Coord2(1d, 1d) },
            reversedOpen.Segments.Select(segment => segment.EndPoint));
        var genericReversedOpen = open.Reversed<Path031.BezierPath<Coord2>>();
        Assert.Equal(open.StartPoint, genericReversedOpen.StartPoint);
        Assert.Equal(reversedOpen.Segments, genericReversedOpen.Segments);

        var cubic = Path031.BezierPath<Coord2>.FromPoints(new(0d, 0d),
            new[] { new Path031.PathSegment<Coord2>(new(1d, 2d), new(3d, 4d), new(5d, 6d)) });
        var reversedCubic = cubic.Reversed();
        Assert.Equal(new Coord2(3d, 4d), reversedCubic.Segments[0].Control1);
        Assert.Equal(new Coord2(1d, 2d), reversedCubic.Segments[0].Control2);
    }

    [Fact]
    public void BuilderCreatesRustCompatibleLineAndCubicSegments()
    {
        var path = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(3d, 0d)).CurveTo((new(4d, 1d), new(5d, 1d)), new(6d, 0d)).Build();
        Assert.Equal(new Coord2(1.0002d, 0d), path.Segments[0].Control1);
        Assert.InRange(Math.Abs(path.Segments[0].Control2.X - 2.0001d), 0d, 1e-12d);
        Assert.Equal(new Coord2(4d, 1d), path.Segments[1].Control1);
        Assert.Equal(new Coord2(5d, 1d), path.Segments[1].Control2);
    }

    [Fact]
    public void CalculatesExactAndFastBoundsAcrossAllPathSegments()
    {
        var path = Path031.BezierPath<Coord2>.FromPoints(new(0d, 0d), new[]
        {
            new Path031.PathSegment<Coord2>(new(0d, 10d), new(10d, 10d), new(10d, 0d)),
            new Path031.PathSegment<Coord2>(new(20d, 0d), new(25d, 0d), new(25d, -2d))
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
        var path = Path031.BezierPath<Coord2>.FromPoints(new(4d, 5d), Array.Empty<Path031.PathSegment<Coord2>>());
        Assert.Equal((Coord2.Origin, Coord2.Origin), path.BoundingBox());
        Assert.Equal((Coord2.Origin, Coord2.Origin), path.FastBoundingBox());
    }

    [Fact]
    public void CirclePathTightAndFastBoundsMatchPinnedFixtures()
    {
        var circle = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new(5d, 5d), 4d).ToPath();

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
        var clockwise = Path031.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 1d)).LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).Build();
        var anticlockwise = Path031.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();

        Assert.True(Path031.PathAlgorithms.IsClockwise(clockwise));
        Assert.False(Path031.PathAlgorithms.IsClockwise(anticlockwise));
        Assert.True(Path031.PathAlgorithms.PointsAreClockwise(Array.Empty<Coord2>()));
    }

    [Fact]
    public void FindsPathLineAndPathPathIntersectionsWithSectionParameters()
    {
        var horizontal = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 1d)).LineTo(new(4d, 1d)).Build();
        var vertical = Path031.BezierPathBuilder<Coord2>.Start(new(2d, 0d)).LineTo(new(2d, 2d)).Build();
        var lineHits = Path031.PathAlgorithms.IntersectsLine(horizontal, new(2d, 0d), new(2d, 2d));
        Assert.Single(lineHits);
        Assert.Equal((nuint)0, lineHits[0].SegmentIndex);
        Assert.InRange(lineHits[0].CurveT, 0.49d, 0.51d);
        Assert.InRange(lineHits[0].LineT, 0.49d, 0.51d);

        var pathHits = Path031.PathAlgorithms.IntersectsPath(horizontal, vertical, 0.01d);
        Assert.Single(pathHits);
        Assert.Equal((nuint)0, pathHits[0].First.SegmentIndex);
        Assert.Equal((nuint)0, pathHits[0].Second.SegmentIndex);
        var firstPoint = horizontal.ToCurves()[0].PointAtPos(pathHits[0].First.CurveT);
        var secondPoint = vertical.ToCurves()[0].PointAtPos(pathHits[0].Second.CurveT);
        Assert.InRange(firstPoint.DistanceTo(secondPoint), 0d, 0.01d);
    }

    [Fact]
    public void ContainsInteriorPointsButExcludesSquareEdgesAndOutsidePoints()
    {
        var square = Path031.BezierPathBuilder<Coord2>.Start(new(1d, 2d))
            .LineTo(new(9d, 2d)).LineTo(new(9d, 8d)).LineTo(new(1d, 8d)).LineTo(new(1d, 2d)).Build();
        Assert.True(Path031.PathAlgorithms.ContainsPoint(square, new(5d, 5d)));
        Assert.True(Path031.PathAlgorithms.ContainsPoint(square, new(3d, 4d)));
        Assert.True(Path031.PathAlgorithms.ContainsPoint(square, new(1.001d, 2.001d)));
        Assert.True(Path031.PathAlgorithms.ContainsPoint(square, new(8.999d, 2.001d)));
        Assert.True(Path031.PathAlgorithms.ContainsPoint(square, new(1.001d, 7.999d)));
        Assert.True(Path031.PathAlgorithms.ContainsPoint(square, new(8.999d, 7.999d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(square, new(5d, 2d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(square, new(1d, 4d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(square, new(5d, 20d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(square, new(-5d, 5d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(square, new(5d, -5d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(square, new(20d, 5d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(square, new(3d, 20d)));
    }

    [Fact]
    public void SquareVerticesAndAdjacentBoundaryPointsMatchPinned031RustOracle()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-contains-point-square-boundary-0.3.1.csv"));
        var square = Path031.BezierPath<Coord2>.FromPoints(new(1d, 2d), new[]
        {
            new Path031.PathSegment<Coord2>(new(3d, 2d), new(6d, 2d), new(9d, 2d)),
            new Path031.PathSegment<Coord2>(new(9d, 4d), new(9d, 6d), new(9d, 8d)),
            new Path031.PathSegment<Coord2>(new(6d, 8d), new(3d, 8d), new(1d, 8d)),
            new Path031.PathSegment<Coord2>(new(1d, 6d), new(1d, 4d), new(1d, 2d))
        });

        Assert.Equal(14, fixture.Length);
        var mismatches = new List<string>();
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            Assert.Equal("point", fields[0]);
            var x = double.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var y = double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            var expected = bool.Parse(fields[3]);
            var actual = Path031.PathAlgorithms.ContainsPoint(square, new Coord2(x, y));
            if (expected != actual)
            {
                var hits = Path031.PathAlgorithms.IntersectsRay(square, new Coord2(9.01d, 8.01d), new Coord2(x, y));
                mismatches.Add($"({x:R},{y:R}): Rust={expected}, C#={actual}, " +
                    $"C# hits=[{string.Join("; ", hits.Select(hit => $"segment={hit.SegmentIndex},curveT={hit.CurveT:R},lineT={hit.LineT:R}"))}]");
            }
        }
        var boundaryRayHit = Assert.Single(Path031.PathAlgorithms.IntersectsRay(square,
            new Coord2(9.01d, 8.01d), new Coord2(5d, 8d)));
        Assert.Equal((nuint)2, boundaryRayHit.SegmentIndex);
        Assert.InRange(Math.Abs(boundaryRayHit.CurveT - 0.4549040912235224d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(boundaryRayHit.LineT - 0.9999999999999978d), 0d, 1e-12d);
        Assert.Empty(mismatches);
    }

    [Fact]
    public void ContainsPointsInCubicCircleApproximationAndRejectsExteriorPoints()
    {
        const double handle = 2.2091389993231738d;
        var circle = Path031.BezierPath<Coord2>.FromPoints(new(9d, 5d), new[]
        {
            new Path031.PathSegment<Coord2>(new(9d, 5d + handle), new(5d + handle, 9d), new(5d, 9d)),
            new Path031.PathSegment<Coord2>(new(5d - handle, 9d), new(1d, 5d + handle), new(1d, 5d)),
            new Path031.PathSegment<Coord2>(new(1d, 5d - handle), new(5d - handle, 1d), new(5d, 1d)),
            new Path031.PathSegment<Coord2>(new(5d + handle, 1d), new(9d, 5d - handle), new(9d, 5d))
        });
        Assert.True(Path031.PathAlgorithms.ContainsPoint(circle, new(5d, 5d)));
        Assert.True(Path031.PathAlgorithms.ContainsPoint(circle, new(7.5d, 7.5d)));
        foreach (var point in new[]
        {
            new Coord2(8.8d, 5d), new(8.9d, 5d), new(8.99d, 5d), new(8.999d, 5d),
            new(5d, 8.8d), new(5d, 8.9d), new(5d, 8.99d),
            new(1.2d, 5d), new(1.1d, 5d), new(1.01d, 5d),
            new(5d, 1.2d), new(5d, 1.1d), new(5d, 1.01d)
        })
            Assert.True(Path031.PathAlgorithms.ContainsPoint(circle, point), $"Expected {point} to be inside the pinned near-edge region.");
        Assert.False(Path031.PathAlgorithms.ContainsPoint(circle, new(8.5d, 8.5d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(circle, new(1.4d, 1.5d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(circle, new(1.5d, 1.5d)));
    }

    [Fact]
    public void CubicCircleBoundaryAndNormalOffsetsMatchPinned031RustOracle()
    {
        const double handle = 2.2091389993231738d;
        var circle = Path031.BezierPath<Coord2>.FromPoints(new(9d, 5d), new[]
        {
            new Path031.PathSegment<Coord2>(new(9d, 5d + handle), new(5d + handle, 9d), new(5d, 9d)),
            new Path031.PathSegment<Coord2>(new(5d - handle, 9d), new(1d, 5d + handle), new(1d, 5d)),
            new Path031.PathSegment<Coord2>(new(1d, 5d - handle), new(5d - handle, 1d), new(5d, 1d)),
            new Path031.PathSegment<Coord2>(new(5d + handle, 1d), new(9d, 5d - handle), new(9d, 5d))
        });
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-contains-point-cubic-circle-boundary-0.3.1.csv"));

        Assert.Equal(24, fixture.Length);
        var mismatches = new List<string>();
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            Assert.Equal("point", fields[0]);
            var x = double.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var y = double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            var expected = bool.Parse(fields[3]);
            var actual = Path031.PathAlgorithms.ContainsPoint(circle, new Coord2(x, y));
            if (expected != actual)
                mismatches.Add($"({x:R},{y:R}): Rust={expected}, C#={actual}");
        }
        Assert.Empty(mismatches);
    }

    [Fact]
    public void HandlesBothLobesOfASelfCrossingFigureEight()
    {
        var figureEight = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(-2d, 2d)).LineTo(new(-4d, 0d)).LineTo(new(-2d, -2d)).LineTo(new(0d, 0d))
            .LineTo(new(2d, 2d)).LineTo(new(4d, 0d)).LineTo(new(2d, -2d)).LineTo(new(0d, 0d)).Build();
        Assert.True(Path031.PathAlgorithms.ContainsPoint(figureEight, new(-2d, 0d)));
        Assert.True(Path031.PathAlgorithms.ContainsPoint(figureEight, new(2d, 0d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(figureEight, new(0d, 3d)));
    }

    [Fact]
    public void HandlesContainmentRayCollinearWithAPathEdge()
    {
        var triangle = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(2d, 2d)).LineTo(new(4d, 4d)).LineTo(new(0d, 4d)).LineTo(new(0d, 0d)).Build();
        Assert.True(Path031.PathAlgorithms.ContainsPoint(triangle, new(1d, 3d)));
        Assert.False(Path031.PathAlgorithms.ContainsPoint(triangle, new(2d, 2d)));
    }

    [Fact]
    public void CShapeRepeatedYLedgedContainmentMatchesPinned031RustOracle()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-contains-point-cshape-0.3.1.csv"));
        var vertices = new[]
        {
            new Coord2(0d, 0d), new(100d, 0d), new(100d, 20d), new(25d, 20d),
            new(25d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        };
        var segments = Enumerable.Range(0, vertices.Length).Select(index =>
        {
            var start = vertices[index];
            var end = vertices[(index + 1) % vertices.Length];
            var delta = end - start;
            return new Path031.PathSegment<Coord2>(
                start + delta * (1d / 3d), start + delta * (2d / 3d), end);
        });
        var path = Path031.BezierPath<Coord2>.FromPoints(vertices[0], segments);

        Assert.Equal(6, fixture.Length);
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            Assert.Equal("point", fields[0]);
            var x = double.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var y = double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            var expected = bool.Parse(fields[3]);
            Assert.Equal(expected, Path031.PathAlgorithms.ContainsPoint(path, new Coord2(x, y)));
        }
    }

    private readonly struct PathFactoryCurve : Bezier031.IBezierCurveFactory<PathFactoryCurve, Coord2>
    {
        public PathFactoryCurve(
            Coord2 startPoint,
            (Coord2 Control1, Coord2 Control2) controlPoints,
            Coord2 endPoint)
            => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

        public Coord2 StartPoint { get; }
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; }
        public Coord2 EndPoint { get; }

        public PathFactoryCurve Clone() => this;

        public static PathFactoryCurve FromPoints(
            Coord2 startPoint,
            (Coord2 Control1, Coord2 Control2) controlPoints,
            Coord2 endPoint) => new(startPoint, controlPoints, endPoint);
    }

    private sealed class CountingPath(Coord2 startPoint, IReadOnlyList<Path031.PathSegment<Coord2>> segments)
        : Path031.IBezierPath<Coord2>
    {
        public Coord2 StartPoint { get; } = startPoint;
        public int EnumerationCount { get; private set; }

        public IEnumerable<Path031.PathSegment<Coord2>> GetSegments()
        {
            EnumerationCount++;
            foreach (var segment in segments)
                yield return segment;
        }
    }

}
