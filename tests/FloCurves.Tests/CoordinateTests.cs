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
}
