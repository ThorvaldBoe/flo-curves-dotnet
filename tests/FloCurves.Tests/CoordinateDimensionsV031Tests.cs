using FloCurves.Geometry;
using Coord1 = FloCurves.Supplemental.V0_3_1.Geometry.Coord1;
using Bounds = FloCurves.Geometry.Bounds<FloCurves.Supplemental.V0_3_1.Geometry.Coord1>;
using Curve = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Supplemental.V0_3_1.Geometry.Coord1>;

namespace FloCurves.Tests;

public class CoordinateDimensionsV031Tests
{
    [Fact]
    public void Coord1MatchesTheRustScalarCoordinateDefaults()
    {
        var first = new Coord1(3d);
        var second = new Coord1(4d);

        Assert.Equal(new Coord1(0d), Coord1.Origin);
        Assert.Equal((nuint)1, Coord1.ComponentCount);
        Assert.Equal(3d, first.GetComponent(0));
        Assert.Equal(3d, first.GetComponent(27));
        Assert.Equal(new Coord1(7d), first + second);
        Assert.Equal(new Coord1(-1d), first - second);
        Assert.Equal(new Coord1(6d), first * 2d);
        Assert.Equal(new Coord1(5d), Coord1.FromComponents([5d]));
        Assert.Equal(new Coord1(4d), Coord1.FromBiggestComponents(first, second));
        Assert.Equal(new Coord1(3d), Coord1.FromSmallestComponents(first, second));
        Assert.Equal(12d, first.Dot(second));
        Assert.Equal(1d, first.DistanceTo(second));
        Assert.Equal(3d, first.Magnitude());
    }

    [Fact]
    public void Coord1WorksWithGenericCubicCurveAndBoundsOperations()
    {
        var curve = Curve.FromPoints(new Coord1(0d), (new Coord1(1d), new Coord1(2d)), new Coord1(3d));

        Assert.Equal(new Coord1(1.5d), curve.PointAtPos(0.5d));
        Assert.Equal(new Bounds(new Coord1(0d), new Coord1(3d)), curve.BoundingBox<Bounds>());
        Assert.True(new Bounds(new Coord1(0d), new Coord1(2d))
            .Overlaps(new Bounds(new Coord1(2d), new Coord1(4d))));
    }
}
