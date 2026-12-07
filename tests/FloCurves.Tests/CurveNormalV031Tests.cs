using FloCurves;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveNormalV031Tests
{
    [Fact]
    public void NormalForStraightLinePointsUp()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, 0d));
        var normal = curve.NormalAtPos(0.5d);

        Assert.True(Math.Abs(normal.X) < 0.01d);
        Assert.True(normal.Y > 0.01d);
    }

    [Fact]
    public void NormalAtCurveStartFollowsTheFirstControlPoint()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 1d), new(7d, 0d)), new(10d, 0d));
        var normal = curve.NormalAtPos(0d);

        Assert.True(normal.X < 0d);
        Assert.True(Math.Abs(normal.Y) < 0.01d);
    }
}
