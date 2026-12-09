using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveNormalV080Tests
{
    private static Curve<Coord2> Curve(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end)
        => Curve<Coord2>.FromPoints(start, (control1, control2), end);

    private static void AssertUnitNormalFacingUp(Curve<Coord2> curve, double t)
    {
        var normal = curve.NormalAtPos(t).ToUnitVector();
        Assert.True(Math.Abs(normal.X) < 0.01d, $"Expected a vertical normal, got {normal} at t={t}.");
        Assert.True(normal.Y > 0.01d, $"Expected an upward normal, got {normal} at t={t}.");
    }

    private static void AssertUnitNormalFacingNorthwest(Curve<Coord2> curve, double t)
    {
        var normal = curve.NormalAtPos(t).ToUnitVector();
        Assert.True(normal.X < -0.01d, $"Expected a negative x component, got {normal} at t={t}.");
        Assert.True(normal.Y > 0.01d, $"Expected a positive y component, got {normal} at t={t}.");
        Assert.True(Math.Abs(-normal.X - normal.Y) < 0.01d, $"Expected a 45 degree normal, got {normal} at t={t}.");
    }

    [Fact]
    public void OrdinaryScaleStraightLineHasRawUpwardNormal()
    {
        var curve = Curve(new(0d, 0d), new(3d, 0d), new(7d, 0d), new(10d, 0d));
        var normal = curve.NormalAtPos(0.5d);

        Assert.True(Math.Abs(normal.X) < 0.01d, $"Expected a vertical raw normal, got {normal}.");
        Assert.True(normal.Y > 0.01d, $"Expected an upward raw normal, got {normal}.");
    }

    [Fact]
    public void ShortLineAtOriginHasUpwardNormal()
    {
        var curve = Curve(new(0d, 0d), new(0.0000000003d, 0d), new(0.0000000007d, 0d), new(0.000000001d, 0d));
        AssertUnitNormalFacingUp(curve, 0.5d);
    }

    [Fact]
    public void ShortLineAwayFromOriginHasUpwardNormalAtMidpoint()
    {
        var curve = Curve(new(10d, 10d), new(10.0000000003d, 10d), new(10.0000000007d, 10d), new(10.000000001d, 10d));
        AssertUnitNormalFacingUp(curve, 0.5d);
    }

    [Fact]
    public void ShortLineAwayFromOriginHasUpwardNormalAtStart()
    {
        var curve = Curve(new(10d, 10d), new(10.0000000003d, 10d), new(10.0000000007d, 10d), new(10.000000001d, 10d));
        AssertUnitNormalFacingUp(curve, 0d);
    }

    [Fact]
    public void ShortLineWithOverlappingControlPointsKeepsUpwardNormalThroughoutInterior()
    {
        var curve = Curve(new(0d, 0d), new(0d, 0d), new(0.000000001d, 0d), new(0.000000001d, 0d));
        for (var sample = 1; sample < 100; sample++)
            AssertUnitNormalFacingUp(curve, sample / 100d);
    }

    [Fact]
    public void ShortLineWithOverlappingControlPointsKeepsUpwardNormalAtStart()
    {
        var curve = Curve(new(0d, 0d), new(0d, 0d), new(0.000000001d, 0d), new(0.000000001d, 0d));
        AssertUnitNormalFacingUp(curve, 0d);
    }

    [Fact]
    public void ShortLineWithOverlappingControlPointsKeepsUpwardNormalAtEnd()
    {
        var curve = Curve(new(0d, 0d), new(0d, 0d), new(0.000000001d, 0d), new(0.000000001d, 0d));
        AssertUnitNormalFacingUp(curve, 1d);
    }

    [Fact]
    public void ShortDiagonalLineHasNorthwestNormalAcrossTheParameterRange()
    {
        var curve = Curve(new(0d, 0d), new(0.0000000003d, 0.0000000003d), new(0.0000000007d, 0.0000000007d), new(0.000000001d, 0.000000001d));
        for (var sample = 0; sample <= 100; sample++)
            AssertUnitNormalFacingNorthwest(curve, sample / 100d);
    }

    [Fact]
    public void ShortDiagonalLineWithOverlappingControlPointsHasNorthwestNormalAcrossTheParameterRange()
    {
        var curve = Curve(new(0d, 0d), new(0d, 0d), new(0.000000001d, 0.000000001d), new(0.000000001d, 0.000000001d));
        for (var sample = 0; sample <= 100; sample++)
            AssertUnitNormalFacingNorthwest(curve, sample / 100d);
    }

    [Fact]
    public void PointCurveHasZeroNormal()
    {
        var curve = Curve(new(0d, 0d), new(0d, 0d), new(0d, 0d), new(0d, 0d));
        var normal = curve.NormalAtPos(0.5d);
        Assert.True(Math.Abs(normal.X) < 0.0001d);
        Assert.True(normal.Y < 0.0001d);
    }

    [Fact]
    public void NormalAtStartFollowsTheFirstControlPoint()
    {
        var curve = Curve(new(0d, 0d), new(0d, 1d), new(7d, 0d), new(10d, 0d));
        var normal = curve.NormalAtPos(0d);
        Assert.True(normal.X < 0d);
        Assert.True(Math.Abs(normal.Y) < 0.01d);
    }

    [Fact]
    public void GenericCurveNormalAndTangentHelpersAcceptNonBuiltInCurves()
    {
        var builtIn = Curve(new(0d, 1d), new(0.5d, 1.5d), new(1.5d, 2.5d), new(2d, 3d));
        var generic = new GenericCurve(builtIn);
        var expectedNormal = builtIn.NormalAtPos(0.5d);
        var expectedTangent = builtIn.TangentAtPos(0.5d);

        var actualNormal = CurveGeometryExtensions.NormalAtPos<GenericCurve, Coord2>(generic, 0.5d);
        var actualTangent = CurveGeometryExtensions.TangentAtPos<GenericCurve, Coord2>(generic, 0.5d);
        var tangentFactory = Tangent<Coord2>.From<GenericCurve>(generic).At(0.5d);

        Assert.Equal(expectedNormal, actualNormal);
        Assert.Equal(expectedTangent, actualTangent);
        Assert.Equal(expectedTangent, tangentFactory);
    }

    private sealed class GenericCurve(Curve<Coord2> curve) : IBezierCurve<GenericCurve, Coord2>
    {
        public Coord2 StartPoint => curve.StartPoint;
        public Coord2 EndPoint => curve.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => curve.ControlPoints;
        public GenericCurve Clone() => this;
    }
}
