using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Geometry;
using OneDimensionalCurve = FloCurves.V0_8_0.Bezier.Curve<FloCurves.V0_8_0.Geometry.Coord1>;
using ThreeDimensionalCurve = FloCurves.V0_8_0.Bezier.Curve<FloCurves.V0_8_0.Geometry.Coord3>;

namespace FloCurves.Tests;

public class CoordinateDimensionsV080Tests
{
    [Fact]
    public void Coord1ImplementsGenericArithmeticAndGeometryOperations()
    {
        var first = new Coord1(3d);
        var second = new Coord1(4d);
        Assert.Equal(new Coord1(0d), Coord1.Origin);
        Assert.Equal(1, Coord1.ComponentCount);
        Assert.Equal(3d, first.GetComponent(0));
        Assert.Equal(new Coord1(7d), first + second);
        Assert.Equal(new Coord1(-1d), first - second);
        Assert.Equal(new Coord1(6d), first * 2d);
        Assert.Equal(new Coord1(5d), Coord1.FromComponents([5d]));
        Assert.Equal(new Coord1(4d), Coord1.FromBiggestComponents(first, second));
        Assert.Equal(new Coord1(3d), Coord1.FromSmallestComponents(first, second));
        Assert.Equal(3d, first.Magnitude());
        Assert.Equal(12d, first.Dot(second));
        Assert.Equal(1d, first.DistanceTo(second));
        Assert.Equal(new Coord1(3.2d), new Coord1(3.24d).Round(0.1d));
        Assert.Equal(new[] { new Coord1(1.5d), new Coord1(3d), new Coord1(4.5d) },
            CoordinateOperations.Smooth(new[] { new Coord1(1d), new Coord1(3d), new Coord1(5d) }, new[] { 0.25d, 0.5d, 0.25d }));
    }

    [Fact]
    public void Coord3ImplementsThreeDimensionalArithmeticAndCoordinateConstruction()
    {
        var first = new Coord3(1d, 2d, 3d);
        var second = new Coord3(new Coord2(4d, 5d), 6d);
        Assert.Equal(new Coord3(0d, 0d, 0d), Coord3.Origin);
        Assert.Equal(3, Coord3.ComponentCount);
        Assert.Equal(3d, first.GetComponent(2));
        Assert.Equal(new Coord3(5d, 7d, 9d), first + second);
        Assert.Equal(new Coord3(-3d, -3d, -3d), first - second);
        Assert.Equal(new Coord3(2d, 4d, 6d), first * 2d);
        Assert.Equal(new Coord3(7d, 8d, 9d), Coord3.FromComponents([7d, 8d, 9d]));
        Assert.Equal(new Coord3(4d, 5d, 6d), Coord3.FromBiggestComponents(first, second));
        Assert.Equal(first, Coord3.FromSmallestComponents(first, second));
        Assert.Equal(Math.Sqrt(14d), first.Magnitude(), 10);
        Assert.Equal(32d, first.Dot(second));
        Assert.Equal(Math.Sqrt(27d), first.DistanceTo(second), 10);
        var rounded = new Coord3(1.24d, 2.26d, 3.44d).Round(0.1d);
        Assert.Equal(1.2d, rounded.X, 10);
        Assert.Equal(2.3d, rounded.Y, 10);
        Assert.Equal(3.4d, rounded.Z, 10);
    }

    [Fact]
    public void GenericBezierEvaluationWorksInOneAndThreeDimensions()
    {
        var one = OneDimensionalCurve.FromPoints(new Coord1(0d), (new Coord1(1d), new Coord1(2d)), new Coord1(3d));
        Assert.Equal(new Coord1(1.5d), one.PointAtPos(0.5d));

        var three = ThreeDimensionalCurve.FromPoints(new(0d, 0d, 0d),
            (new Coord3(1d, 2d, 3d), new Coord3(4d, 5d, 6d)), new(7d, 8d, 9d));
        Assert.Equal(new Coord3(2.75d, 3.625d, 4.5d), three.PointAtPos(0.5d));
    }
}


