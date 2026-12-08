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
}
