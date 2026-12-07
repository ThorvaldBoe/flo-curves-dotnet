using FloCurves;
using FloCurves.Geometry;
using Line = FloCurves.V0_8_0.Line.Line<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class LineRustFixturesV080Tests
{
    [Fact]
    public void NearestPointAndParameterMatchThePinnedRustFixtures()
    {
        var xAxis = new Line(new(0d, 0d), new(1d, 0d));
        AssertPointNear(new(100d, 0d), xAxis.NearestPoint(new(100d, 20d)), 0.01d);
        var offsetX = new Line(new(0d, 30d), new(1d, 30d));
        AssertPointNear(new(100d, 30d), offsetX.NearestPoint(new(100d, 20d)), 0.01d);
        var yAxis = new Line(new(0d, 0d), new(0d, 1d));
        AssertPointNear(new(0d, 20d), yAxis.NearestPoint(new(100d, 20d)), 0.01d);
        var offsetY = new Line(new(30d, 0d), new(30d, 1d));
        AssertPointNear(new(30d, 20d), offsetY.NearestPoint(new(100d, 20d)), 0.01d);

        var diagonal = new Line(new(4d, 5d), new(7d, 9d));
        AssertPointNear(new(4d, 5d), diagonal.NearestPoint(new(4d, 5d)), 0.01d);
        var perpendicularThroughOrigin = new Line(new(4d, 5d), new(0d, 8d));
        var originProbe = perpendicularThroughOrigin.PointAtPos(2d);
        AssertPointNear(new(4d, 5d), diagonal.NearestPoint(originProbe), 0.01d);
        Assert.InRange(Math.Abs(diagonal.NearestPos(originProbe)), 0d, 0.01d);

        var probe = new Coord2(1d, 5d);
        AssertPointNear(IterativeNearestPoint(diagonal: new Line(new(0d, 0d), new(10d, 7d)), probe),
            new Line(new(0d, 0d), new(10d, 7d)).NearestPoint(probe), 0.1d);

        var atThirtyPercent = diagonal.PointAtPos(0.3d);
        var perpendicularAtPoint = new Line(atThirtyPercent, new(atThirtyPercent.X - 4d, atThirtyPercent.Y + 3d));
        var offLineProbe = perpendicularAtPoint.PointAtPos(2d);
        Assert.InRange(Math.Abs(diagonal.NearestPos(offLineProbe) - 0.3d), 0d, 0.01d);
        AssertPointNear(atThirtyPercent, diagonal.NearestPoint(offLineProbe), 0.01d);
    }

    [Fact]
    public void AngleFixturesMatchThePinnedRustConvention()
    {
        Assert.InRange(Math.Abs(new Line(new(1d, 1d), new(2d, 1d)).Angle()), 0d, 0.01d);
        Assert.InRange(Math.Abs(new Line(new(2d, 1d), new(1d, 1d)).Angle() - Math.PI), 0d, 0.01d);
        Assert.InRange(Math.Abs(new Line(new(1d, 1d), new(1d, 2d)).Angle() - Math.PI / 2d), 0d, 0.01d);
        Assert.InRange(Math.Abs(new Line(new(1d, 2d), new(1d, 1d)).Angle() - 3d * Math.PI / 2d), 0d, 0.01d);

        var risingLeft = new Line(new(1d, 1d), new(0d, 2d));
        var risingRight = new Line(new(1d, 1d), new(2d, 2d));
        Assert.InRange(Math.Abs(risingLeft.AngleTo(risingRight) - Math.PI / 2d), 0d, 0.01d);
        Assert.InRange(Math.Abs(risingRight.AngleTo(risingLeft) - 3d * Math.PI / 2d), 0d, 0.01d);
    }

    private static Coord2 IterativeNearestPoint(Line diagonal, Coord2 point)
    {
        var minimumDistance = double.MaxValue;
        var nearest = diagonal.PointAtPos(0d);
        for (var index = -200; index <= 300; index++)
        {
            var candidate = diagonal.PointAtPos(index / 100d);
            var distance = candidate.DistanceTo(point);
            if (distance < minimumDistance)
            {
                minimumDistance = distance;
                nearest = candidate;
            }
        }
        return nearest;
    }

    private static void AssertPointNear(Coord2 expected, Coord2 actual, double tolerance)
    {
        Assert.InRange(actual.DistanceTo(expected), 0d, tolerance);
    }
}
