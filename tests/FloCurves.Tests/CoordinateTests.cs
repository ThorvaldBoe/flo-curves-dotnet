namespace FloCurves.Tests;

public class CoordinateTests
{
    [Fact]
    public void DistanceAndDotMatchUpstreamFixtures()
    {
        Assert.Equal(7d, new Coord2(1d, 1d).DistanceTo(new Coord2(1d, 8d)));
        Assert.Equal(10d, new Coord2(2d, 1d).Dot(new Coord2(3d, 4d)));
    }

    [Fact]
    public void UnitVectorHandlesAxesAndTheOrigin()
    {
        Assert.Equal(new Coord2(0d, 1d), new Coord2(0d, 1d).ToUnitVector());
        Assert.Equal(new Coord2(0d, 1d), new Coord2(0d, 2d).ToUnitVector());
        Assert.Equal(new Coord2(0d, 0d), new Coord2(0d, 0d).ToUnitVector());
        Assert.InRange(Math.Abs(new Coord2(4d, 2d).ToUnitVector().Magnitude() - 1d), 0d, 0.01d);
    }

    [Fact]
    public void RoundingMatchesUpstreamFixtures()
    {
        Assert.Equal(new Coord2(1.11d, 2.22d), new Coord2(1.1111d, 2.2222d).Round(0.01d));
        Assert.Equal(new Coord2(1d, 2d), new Coord2(1.1111d, 2.2222d).Round(1d));
        Assert.Equal(new Coord2(1d, 3d), new Coord2(1.1111d, 2.5555d).Round(1d));
    }
    [Fact]
    public void CoordinateDefaultsPreserveNegativeRoundingAndSmoothBoundaryBehavior()
    {
        Assert.Equal(new Coord2(-2d, 3d), new Coord2(-1.5d, 2.5d).Round(1d));
        Assert.Equal(new Coord2(1d, -1d), new Coord2(1.2d, -1.2d).Round(-0.5d));
        Assert.True(new Coord2(0d, 0d).IsNearTo(new Coord2(3d, 4d), -5d));
        Assert.True(new Coord2(double.NaN, 0d).IsNaN());
        Assert.False(new Coord2(double.PositiveInfinity, 0d).IsNaN());

        Coord2[] points = [new(2d, 4d), new(6d, 8d), new(10d, 12d)];
        var smoothed = CoordinateOperations.Smooth(points, [0.25d, 0.5d, 0.25d]);
        Assert.Equal([new Coord2(3d, 5d), new Coord2(6d, 8d), new Coord2(9d, 11d)], smoothed);
        Assert.Equal([Coord2.Origin, Coord2.Origin, Coord2.Origin],
            CoordinateOperations.Smooth(points, Array.Empty<double>()));
        Assert.Empty(CoordinateOperations.Smooth(Array.Empty<Coord2>(), [0.25d, 0.5d, 0.25d]));
    }
}
