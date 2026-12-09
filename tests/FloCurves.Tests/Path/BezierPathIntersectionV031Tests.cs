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
}
