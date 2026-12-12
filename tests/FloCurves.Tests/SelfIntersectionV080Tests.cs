using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class SelfIntersectionV080Tests
{
    private readonly struct CustomCurve : IBezierCurve<CustomCurve, Coord2>
    {
        private readonly Curve<Coord2> curve;

        public CustomCurve(Curve<Coord2> curve) => this.curve = curve;
        public Coord2 StartPoint => curve.StartPoint;
        public Coord2 EndPoint => curve.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => curve.ControlPoints;
        public CustomCurve Clone() => this;
    }

    [Fact]
    public void FindsSimplePinnedSelfIntersection()
    {
        var curve = Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        AssertIntersectionIsNear(curve, 0.01d);
    }

    [Fact]
    public void FindsPinnedWholeCurveLoopAtTheParameterBoundaries()
    {
        var curve = Curve<Coord2>.FromPoints(new(205d, 159d), (new(81d, 219d), new(287d, 227d)), new(205d, 159d));
        var intersection = AssertIntersectionIsNear(curve, 0.01d);

        Assert.True(intersection.FirstT <= 0d);
        Assert.True(intersection.SecondT >= 1d);
        Assert.InRange(Math.Abs(intersection.FirstT), 0d, 1e-12d);
        Assert.InRange(Math.Abs(intersection.SecondT - 1d), 0d, 1e-12d);
    }

    [Fact]
    public void FindsPinnedNarrowLoopSelfIntersection()
    {
        var curve = Curve<Coord2>.FromPoints(new(549.2899780273438d, 889.4202270507813d),
            (new(553.4288330078125d, 893.8638305664063d), new(542.5203247070313d, 889.04931640625d)),
            new(548.051025390625d, 891.1853637695313d));
        AssertIntersectionIsNear(curve, 0.01d);
    }

    [Fact]
    public void ReturnsNoSelfIntersectionForAnArch()
    {
        var curve = Curve<Coord2>.FromPoints(new(65d, 146d), (new(95d, 213d), new(249d, 218d)), new(256d, 181d));
        Assert.Null(BezierAlgorithms.FindSelfIntersectionPoint(curve, 0.01d));
    }

    [Fact]
    public void GenericSelfIntersectionSearchAcceptsACustomCurveImplementation()
    {
        var builtIn = Curve<Coord2>.FromPoints(new(148d, 151d),
            (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var custom = new CustomCurve(builtIn);
        var curve = (IBezierCurve<CustomCurve, Coord2>)custom;

        var intersection = BezierAlgorithms.FindSelfIntersectionPoint<CustomCurve, Coord2>(custom, 0.01d);

        Assert.NotNull(intersection);
        Assert.InRange(curve.PointAtPos(intersection.Value.FirstT).DistanceTo(
            curve.PointAtPos(intersection.Value.SecondT)), 0d, 0.01d);
    }

    private static (double FirstT, double SecondT) AssertIntersectionIsNear(Curve<Coord2> curve, double accuracy)
    {
        var intersection = Assert.IsType<(double FirstT, double SecondT)>(BezierAlgorithms.FindSelfIntersectionPoint(curve, accuracy));
        var first = curve.PointAtPos(intersection.FirstT);
        var second = curve.PointAtPos(intersection.SecondT);
        Assert.InRange(first.DistanceTo(second), 0d, accuracy);
        return intersection;
    }
}
