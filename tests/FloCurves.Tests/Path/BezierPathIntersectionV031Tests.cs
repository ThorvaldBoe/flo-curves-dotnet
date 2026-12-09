using Path031 = FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests.Path;

public class BezierPathIntersectionV031Tests
{
    [Fact]
    public void IntersectsTwoOffsetCirclePathsAtTwoPairedPoints()
    {
        var first = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new(5d, 5d), 4d).ToPath();
        var second = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new(6d, 5.5d), 4d).ToPath();

        var intersections = Path031.PathAlgorithms.IntersectsPath(first, second, 0.5d);

        Assert.Equal(2, intersections.Count);
        var firstCurves = first.ToCurves();
        var secondCurves = second.ToCurves();
        foreach (var intersection in intersections)
        {
            var firstPoint = firstCurves[checked((int)intersection.First.SegmentIndex)].PointAtPos(intersection.First.CurveT);
            var secondPoint = secondCurves[checked((int)intersection.Second.SegmentIndex)].PointAtPos(intersection.Second.CurveT);
            Assert.InRange(firstPoint.DistanceTo(secondPoint), 0d, 0.5d);
        }
    }

    [Fact]
    public void IntersectsCircleWithVerticalAndNearlyVerticalRays()
    {
        var circle = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new(5d, 5d), 4d).ToPath();
        var center = new Coord2(5d, 5d);

        Assert.Single(Path031.PathAlgorithms.IntersectsLine(circle, center, new(5d, 9.5d)));
        Assert.Single(Path031.PathAlgorithms.IntersectsLine(circle, center, new(5d, 0.5d)));
        Assert.Single(Path031.PathAlgorithms.IntersectsLine(circle, center, new(4.999999999999999d, 9.5d)));
    }

    [Fact]
    public void PathIntersectsRayMatchesPinned031FiniteLineFiltering()
    {
        var path = Path031.BezierPathBuilder<Coord2>.Start(new(2d, -1d))
            .LineTo(new(2d, 1d))
            .Build();

        // Oracle from the exact 0.3.1 tag: path_intersects_ray calls curve_intersects_line,
        // so it clips line_t to [0, 1] even though the function docs describe a ray.
        var hitOnFiniteSegment = Path031.PathAlgorithms.IntersectsRay(path, new(0d, 0d), new(3d, 0d));
        Assert.Single(hitOnFiniteSegment);
        Assert.Equal((nuint)0, hitOnFiniteSegment[0].SegmentIndex);
        Assert.InRange(Math.Abs(hitOnFiniteSegment[0].CurveT - 0.49996249906269086d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(hitOnFiniteSegment[0].LineT - (2d / 3d)), 0d, 1e-12d);

        var beyondSegment = Path031.PathAlgorithms.IntersectsRay(path, new(0d, 0d), new(1d, 0d));
        Assert.Empty(beyondSegment);
    }

    [Fact]
    public void PathLineAndRayIntersectionsIncludeExactSegmentEndpoints()
    {
        var path = Path031.BezierPath<Coord2>.FromPoints(new(2d, -1d), new[]
        {
            new Path031.PathSegment<Coord2>(new(2d, -0.3332d), new(2d, 0.3334d), new(2d, 1d))
        });
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-intersection-endpoints-0.3.1.csv"));
        var expectedCounts = new Dictionary<(string Api, string Name), int>();
        var expectedHits = new Dictionary<(string Api, string Name), List<(nuint Segment, double CurveT, double LineT)>>();

        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            var key = (fields[1], fields[2]);
            if (fields[0] == "case")
            {
                expectedCounts.Add(key, int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture));
                expectedHits.Add(key, []);
            }
            else
            {
                Assert.Equal("hit", fields[0]);
                expectedHits[key].Add((
                    nuint.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture),
                    double.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture),
                    double.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture)));
            }
        }

        var epsilon = 1e-9d;
        var cases = new (string Name, Coord2 Start, Coord2 End)[]
        {
            ("start_forward", new(2d, 0d), new(3d, 0d)),
            ("end_forward", new(1d, 0d), new(2d, 0d)),
            ("start_reverse", new(2d, 0d), new(1d, 0d)),
            ("end_reverse", new(3d, 0d), new(2d, 0d)),
            ("before_crossing", new(1d, 0d), new(2d - epsilon, 0d)),
            ("after_crossing", new(2d + epsilon, 0d), new(3d, 0d))
        };

        foreach (var (name, start, end) in cases)
        foreach (var api in new[]
        {
            (Name: "line", Hits: Path031.PathAlgorithms.IntersectsLine(path, start, end)),
            (Name: "ray", Hits: Path031.PathAlgorithms.IntersectsRay(path, start, end))
        })
        {
            var key = (api.Name, name);
            Assert.Equal(expectedCounts[key], api.Hits.Count);
            var expected = expectedHits[key];
            for (var hitIndex = 0; hitIndex < expected.Count; hitIndex++)
            {
                Assert.Equal(expected[hitIndex].Segment, api.Hits[hitIndex].SegmentIndex);
                Assert.InRange(Math.Abs(expected[hitIndex].CurveT - api.Hits[hitIndex].CurveT), 0d, 1e-10d);
                Assert.InRange(Math.Abs(expected[hitIndex].LineT - api.Hits[hitIndex].LineT), 0d, 1e-12d);
            }
        }
    }
}
