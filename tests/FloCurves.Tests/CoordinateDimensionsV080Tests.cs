using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Geometry;
using Coord1 = FloCurves.Supplemental.V0_8_0.Geometry.Coord1;
using OneDimensionalCurve = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Supplemental.V0_8_0.Geometry.Coord1>;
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
        Assert.Equal((nuint)1, Coord1.ComponentCount);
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
        Assert.Equal((nuint)3, Coord3.ComponentCount);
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
    public void Coord2AndCoord3TupleConversionsMatchTheV080CallShapes()
    {
        var doubleTuple2 = (1.25d, -2.5d);
        var floatTuple2 = (1.25f, -2.5f);
        Assert.Equal(new FloCurves.Coord2(1.25d, -2.5d), Coord2Conversions.FromTuple(doubleTuple2));
        Assert.Equal(new FloCurves.Coord2(1.25d, -2.5d), Coord2Conversions.FromTuple(floatTuple2));
        Assert.Equal(doubleTuple2, new FloCurves.Coord2(1.25d, -2.5d).ToDoubleTuple());
        Assert.Equal(floatTuple2, new FloCurves.Coord2(1.25d, -2.5d).ToSinglePrecisionTuple());

        var doubleTuple3 = (1.25d, -2.5d, 3.75d);
        var floatTuple3 = (1.25f, -2.5f, 3.75f);
        Assert.Equal(new Coord3(1.25d, -2.5d, 3.75d), Coord3.FromTuple(doubleTuple3));
        Assert.Equal(new Coord3(1.25d, -2.5d, 3.75d), Coord3.FromTuple(floatTuple3));
        Assert.Equal(doubleTuple3, new Coord3(1.25d, -2.5d, 3.75d).ToDoubleTuple());
        Assert.Equal(floatTuple3, new Coord3(1.25d, -2.5d, 3.75d).ToSinglePrecisionTuple());

        Assert.Equal(new Coord3(1.25d, -2.5d, 3.75d),
            new Coord3(new FloCurves.Coord2(1.25d, -2.5d), 3.75d));
    }

    [Fact]
    public void ComponentSelectionMatchesRustComparisonsForNaNOperands()
    {
        var nanFirst = new Coord1(double.NaN);
        var number = new Coord1(3d);
        var nanSecond = new Coord1(double.NaN);

        Assert.Equal(number, Coord1.FromBiggestComponents(nanFirst, number));
        Assert.Equal(number, Coord1.FromSmallestComponents(nanFirst, number));
        Assert.True(double.IsNaN(Coord1.FromBiggestComponents(number, nanSecond).Value));
        Assert.True(double.IsNaN(Coord1.FromSmallestComponents(number, nanSecond).Value));

        var coord2NanFirst = new Coord2(double.NaN, double.NaN);
        var coord2Number = new Coord2(3d, 4d);
        var coord2NanSecond = new Coord2(double.NaN, double.NaN);
        Assert.Equal(coord2Number, Coord2.FromBiggestComponents(coord2NanFirst, coord2Number));
        Assert.Equal(coord2Number, Coord2.FromSmallestComponents(coord2NanFirst, coord2Number));
        Assert.True(double.IsNaN(Coord2.FromBiggestComponents(coord2Number, coord2NanSecond).X));
        Assert.True(double.IsNaN(Coord2.FromSmallestComponents(coord2Number, coord2NanSecond).Y));

        var coord3NanFirst = new Coord3(double.NaN, double.NaN, double.NaN);
        var coord3Number = new Coord3(3d, 4d, 5d);
        var coord3NanSecond = new Coord3(double.NaN, double.NaN, double.NaN);
        Assert.Equal(coord3Number, Coord3.FromBiggestComponents(coord3NanFirst, coord3Number));
        Assert.Equal(coord3Number, Coord3.FromSmallestComponents(coord3NanFirst, coord3Number));
        Assert.True(double.IsNaN(Coord3.FromBiggestComponents(coord3Number, coord3NanSecond).Z));
        Assert.True(double.IsNaN(Coord3.FromSmallestComponents(coord3Number, coord3NanSecond).X));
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
    [Fact]
    public void CoordinateUnitVectorExtensionsMatchRustDefinitions()
    {
        Assert.Equal(new Coord1(1d), CoordinateOperations.UnitVector<Coord1>());
        Assert.Equal(new Coord3(1d, 0d, 0d), CoordinateOperations.UnitVector<Coord3>());
        Assert.Equal(new FloCurves.Coord2(1d, 0d), CoordinateOperations.UnitVector<FloCurves.Coord2>());
        Assert.Equal(new FloCurves.Coord2(5d, 6d), FloCurves.Coord2.FromCoordinate(new FloCurves.Coord2(5d, 6d)));

        var zeroAngle = CoordinateOperations.UnitVectorAtAngle<FloCurves.Coord2>(0d);
        Assert.True(zeroAngle.DistanceTo(new FloCurves.Coord2(1d, 0d)) < 0.001d);

        var angled = CoordinateOperations.UnitVectorAtAngle<FloCurves.Coord2>(Math.PI / 2d);
        Assert.InRange(Math.Abs(angled.X), 0d, 1e-15d);
        Assert.Equal(1d, angled.Y, 15);
    }
}
