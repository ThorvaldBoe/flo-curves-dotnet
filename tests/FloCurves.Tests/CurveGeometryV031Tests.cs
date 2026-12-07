using FloCurves;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveGeometryV031Tests
{
    [Fact]
    public void StraightLineBoundsMatchThePinnedEndpoints()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 1d), (new(0.5d, 1.5d), new(1.5d, 2.5d)), new(2d, 3d));
        var bounds = curve.BoundingBox();

        Assert.Equal(new Coord2(0d, 1d), bounds.Min);
        Assert.Equal(new Coord2(2d, 3d), bounds.Max);
    }

    [Fact]
    public void CurvedBoundsIncludeTheInteriorMinimum()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 1d),
            (new(-1.1875291d, 1.5d), new(1.5d, 2.5d)), new(2d, 3d));
        var bounds = curve.BoundingBox();

        Assert.InRange(bounds.Min.DistanceTo(new Coord2(-0.3d, 1d)), 0d, 0.0001d);
        Assert.InRange(bounds.Max.DistanceTo(new Coord2(2d, 3d)), 0d, 0.0001d);
    }

    [Fact]
    public void StraightLineTangentMatchesThePinnedDerivativeAtSeveralParameters()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 1d), (new(0.5d, 1.5d), new(1.5d, 2.5d)), new(2d, 3d));
        var tangent = Tangent<Coord2>.From(curve);

        Assert.Equal(new Coord2(2.25d, 2.25d), tangent.At(0.5d));
        foreach (var t in new[] { 0d, 0.5d, 0.7d, 1d })
        {
            var value = tangent.At(t);
            Assert.InRange(Math.Abs(value.X - value.Y), 0d, 1e-12d);
        }
    }
}
