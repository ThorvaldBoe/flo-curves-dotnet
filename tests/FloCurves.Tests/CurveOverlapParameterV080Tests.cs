using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOverlapParameterV080Tests
{
    [Fact]
    public void ReversedPinnedCurveFixtureReportsDescendingFirstParameterRange()
    {
        var reversed = Curve<Coord2>.FromPoints(new(220d, 220d),
            (new(90d, 30d), new(40d, 140d)), new(10d, 100d));
        var original = Curve<Coord2>.FromPoints(new(10d, 100d),
            (new(40d, 140d), new(90d, 30d)), new(220d, 220d));

        var overlap = BezierAlgorithms.OverlappingRegion(reversed, original);

        Assert.NotNull(overlap);
        Assert.InRange(Math.Abs(overlap.Value.First.Start - 1d), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.First.End), 0d, 0.001d);
    }

    [Fact]
    public void PinnedStraightLineSubsectionReportsItsParameterRange()
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d),
            (new(30d, 100d), new(200d, 100d)), new(220d, 100d));
        var section = new CurveSection<Coord2>(curve, 0.3333d, 0.6666d).ToCurve();

        var overlap = BezierAlgorithms.OverlappingRegion(curve, section);

        Assert.NotNull(overlap);
        Assert.InRange(Math.Abs(overlap.Value.First.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.First.End - 0.6666d), 0d, 0.001d);
    }

    [Fact]
    public void PinnedSameLineWithDifferentControlsReportsFullFirstRange()
    {
        var first = Curve<Coord2>.FromPoints(new(10d, 100d),
            (new(30d, 100d), new(200d, 100d)), new(220d, 100d));
        var differentlyParameterized = Curve<Coord2>.FromPoints(new(10d, 100d),
            (new(50d, 100d), new(180d, 100d)), new(220d, 100d));

        var overlap = BezierAlgorithms.OverlappingRegion(first, differentlyParameterized);

        Assert.NotNull(overlap);
        Assert.InRange(Math.Abs(overlap.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.First.End - 1d), 0d, 0.001d);
    }
}
