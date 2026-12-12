using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveGeometryV080Tests
{
    [Fact]
    public void ScalarAndGenericDerivativeHelpersMatchTheirControlPointDifferences()
    {
        Assert.Equal((9d, -6d, 15d), BezierAlgorithms.Derivative4(1d, 4d, 2d, 7d));
        Assert.Equal((6d, 10d), BezierAlgorithms.Derivative3(1d, 4d, 9d));
        Assert.Equal(3d, BezierAlgorithms.Derivative2(1d, 4d));

        var cubic = BezierAlgorithms.Derivative4(
            new Coord2(1d, 2d), new Coord2(4d, 8d), new Coord2(2d, 10d), new Coord2(7d, 1d));
        Assert.Equal(new Coord2(9d, 18d), cubic.First);
        Assert.Equal(new Coord2(-6d, 6d), cubic.Second);
        Assert.Equal(new Coord2(15d, -27d), cubic.Third);

        var quadratic = BezierAlgorithms.Derivative3(
            new Coord2(1d, 2d), new Coord2(4d, 6d), new Coord2(9d, -1d));
        Assert.Equal(new Coord2(6d, 8d), quadratic.First);
        Assert.Equal(new Coord2(10d, -14d), quadratic.Second);
        Assert.Equal(new Coord2(3d, -5d), BezierAlgorithms.Derivative2(new Coord2(1d, 3d), new Coord2(4d, -2d)));
    }

    [Fact]
    public void DerivativesAndTangentMatchTheRustFixtures()
    {
        var first = BezierAlgorithms.Derivative4(new Coord2(1d, 1d), new Coord2(2d, 2d), new Coord2(3d, 3d), new Coord2(4d, 4d));
        Assert.Equal(new Coord2(3d, 3d), first.First);
        Assert.Equal(new Coord2(3d, 3d), first.Second);
        Assert.Equal(new Coord2(3d, 3d), first.Third);

        var derivativeN = BezierAlgorithms.DerivativeN(new[] { new Coord2(0d, 0d), new Coord2(1d, 1d), new Coord2(2d, 2d) });
        Assert.Equal(new[] { new Coord2(2d, 2d), new Coord2(2d, 2d) }, derivativeN);

        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 1d), (new Coord2(0.5d, 1.5d), new Coord2(1.5d, 2.5d)), new Coord2(2d, 3d));
        var tangent = Tangent<Coord2>.From(curve);
        Assert.Equal(new Coord2(2.25d, 2.25d), tangent.At(0.5d));
        Assert.Equal(new Coord2(2.25d, 2.25d), curve.TangentAtPos(0.5d));

        foreach (var t in new[] { 0d, 0.5d, 0.7d, 1d })
        {
            var value = tangent.At(t);
            Assert.Equal(value.X, value.Y);
        }
    }

    [Fact]
    public void NormalIsTheUnnormalizedCounterclockwisePerpendicular()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(3d, 0d), new Coord2(7d, 0d)), new Coord2(10d, 0d));
        var normal = curve.NormalAtPos(0.5d);
        Assert.True(Math.Abs(normal.X) < 0.01d);
        Assert.True(normal.Y > 0.01d);
    }

    [Fact]
    public void BoundsFindTheInteriorCurveExtremum()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 1d), (new Coord2(-1.1875291d, 1.5d), new Coord2(1.5d, 2.5d)), new Coord2(2d, 3d));
        var (min, max) = curve.BoundingBox();
        Assert.True(min.DistanceTo(new Coord2(-0.3d, 1d)) < 0.0001d);
        Assert.True(max.DistanceTo(new Coord2(2d, 3d)) < 0.0001d);
    }

    [Fact]
    public void StraightCubicBoundsMatchItsEndpoints()
    {
        // Port of bounds.rs::get_straight_line_bounds.
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 1d),
            (new Coord2(0.5d, 1.5d), new Coord2(1.5d, 2.5d)), new Coord2(2d, 3d));

        var bounds = curve.BoundingBox();

        Assert.Equal((new Coord2(0d, 1d), new Coord2(2d, 3d)), bounds);
    }

    [Fact]
    public void FindExtremitiesReturnsThePinnedOrderedParameters()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d),
            (new Coord2(0d, 2d), new Coord2(1d, 2d)), new Coord2(1d, 0d));

        var helperExtremities = BezierAlgorithms.FindExtremities(
            curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);

        Assert.Equal(new[] { 1d, 0.5d }, helperExtremities);
        Assert.Equal(helperExtremities, curve.FindExtremities());
        Assert.Equal((new Coord2(0d, 0d), new Coord2(1d, 1.5d)), curve.BoundingBox());
    }

    [Fact]
    public void EndpointNormalUsesThe080TangentEpsilonAdjustment()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(0d, 0d), new Coord2(1e-9d, 0d)), new Coord2(1e-9d, 0d));
        var normal = curve.NormalAtPos(0d).ToUnitVector();
        Assert.True(Math.Abs(normal.X) < 0.01d);
        Assert.True(normal.Y > 0.01d);
    }

    [Fact]
    public void EndpointTangentUsesThe080EpsilonAdjustment()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(0d, 0d), new Coord2(1e-9d, 0d)), new Coord2(1e-9d, 0d));
        Assert.True(curve.TangentAtPos(0d).X > 0d);
        Assert.Equal(new Coord2(0d, 0d), Tangent<Coord2>.From(curve).At(0d));
    }
}
