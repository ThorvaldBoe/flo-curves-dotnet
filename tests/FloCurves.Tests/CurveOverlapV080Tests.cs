using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOverlapV080Tests
{
    [Fact]
    public void DetectsAnExactCurveAndItsSubsection()
    {
        var curve = Fixture();
        var section = new CurveSection<Coord2>(curve, 0.3333d, 0.6666d).ToCurve();
        var overlap = BezierAlgorithms.OverlappingRegion(curve, section);
        Assert.NotNull(overlap);
        Assert.InRange(Math.Abs(overlap.Value.First.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.First.End - 0.6666d), 0d, 0.001d);
    }

    [Fact]
    public void DetectsCoincidentReversedCurves()
    {
        var curve = Fixture();
        var overlap = BezierAlgorithms.OverlappingRegion(curve, curve.Reverse());
        Assert.NotNull(overlap);
        Assert.Equal(1d, overlap.Value.First.Start);
        Assert.Equal(0d, overlap.Value.First.End);
        Assert.Equal((0d, 1d), overlap.Value.Second);
    }

    [Fact]
    public void DetectsCollinearOverlappingCurvesInEitherOrder()
    {
        var first = Curve<Coord2>.FromPoints(new(10d, 100d), (new(30d, 100d), new(200d, 100d)), new(220d, 100d));
        var second = Curve<Coord2>.FromPoints(new(100d, 100d), (new(110d, 100d), new(130d, 100d)), new(160d, 100d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(first, second));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(second, first));
    }

    [Fact]
    public void RejectsCurvesWithOnlyOneEndpointInCommon()
    {
        var first = Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 2d), new(2d, 2d)), new(3d, 0d));
        var second = Curve<Coord2>.FromPoints(new(3d, 0d), (new(4d, 1d), new(5d, 1d)), new(6d, 0d));
        Assert.Null(BezierAlgorithms.OverlappingRegion(first, second));
    }

    [Fact]
    public void RejectsEndpointContactAndNearTinyOverlap()
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
        var section = new CurveSection<Coord2>(curve, 0.9999999d, 1d).ToCurve();
        Assert.Null(BezierAlgorithms.OverlappingRegion(curve, section));
    }

    private static Curve<Coord2> Fixture() => Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
}
