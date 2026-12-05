using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveSearchV080Tests
{
    [Fact]
    public void FindsTheParameterForAnXCoordinate()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, 1d, -2d, 3d, 4d, (min, max) => min < 1.5d && max > 1.5d);
        Assert.Single(values);
        Assert.InRange(Math.Abs(BezierAlgorithms.Basis(values[0], 1d, -2d, 3d, 4d) - 1.5d), 0d, 0.01d);
    }

    [Fact]
    public void CoordinatesOutsideTheCurveHaveNoMatches()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, 1d, -2d, 3d, 4d, (min, max) => min < 5d && max > 5d);
        Assert.Empty(values);
    }

    [Fact]
    public void SearchesGenericCoordinateBounds()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, new Coord2(1d, 0d), new Coord2(-2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d),
            (min, max) => min.X < 1.5d && max.X > 1.5d);
        Assert.Single(values);
    }
}
