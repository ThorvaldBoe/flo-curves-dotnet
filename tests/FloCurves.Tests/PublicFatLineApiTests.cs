using FatLine031 = FloCurves.Supplemental.V0_3_1.Bezier.FatLine;
using FatLine080 = FloCurves.Supplemental.V0_8_0.Bezier.FatLine;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class SupplementalFatLineTests
{
    [Fact]
    public void Version031SupplementalFatLineSupportsDistanceCurveAndClipT()
    {
        var reference = Curve031.FromPoints(new(0d, 4d), (new(5d / 3d, 4d), new(10d / 3d, 4d)), new(5d, 4d));
        var candidate = Curve031.FromPoints(new(0d, 0d), (new(5d / 3d, 8d / 3d), new(10d / 3d, 16d / 3d)), new(5d, 8d));
        var fatLine = FatLine031.FromCurve(reference);

        Assert.True(fatLine.IsFlat);
        Assert.Equal(4d, fatLine.Distance(new Coord2(2d, 8d)), 12);
        Assert.Equal(new Coord2(4d, 0d), fatLine.DistanceCurve(Curve031.FromPoints(new(0d, 8d), (new(5d / 3d, 8d), new(10d / 3d, 8d)), new(5d, 8d))).StartPoint);
        var clip = fatLine.ClipT(candidate);
        Assert.NotNull(clip);
        Assert.InRange(clip.Value.Min, 0d, 1d);
        Assert.InRange(clip.Value.Max, clip.Value.Min, 1d);
    }

    [Fact]
    public void Version080SupplementalFatLineSupportsDistanceCurveAndClipT()
    {
        var reference = Curve080.FromPoints(new(0d, 4d), (new(5d / 3d, 4d), new(10d / 3d, 4d)), new(5d, 4d));
        var candidate = Curve080.FromPoints(new(0d, 0d), (new(5d / 3d, 8d / 3d), new(10d / 3d, 16d / 3d)), new(5d, 8d));
        var fatLine = FatLine080.FromCurve(reference);

        Assert.True(fatLine.IsFlat);
        Assert.Equal(4d, fatLine.Distance(new Coord2(2d, 8d)), 12);
        Assert.Equal(new Coord2(4d, 0d), fatLine.DistanceCurve(Curve080.FromPoints(new(0d, 8d), (new(5d / 3d, 8d), new(10d / 3d, 8d)), new(5d, 8d))).StartPoint);
        var clip = fatLine.ClipT(candidate);
        Assert.NotNull(clip);
        Assert.InRange(clip.Value.Min, 0d, 1d);
        Assert.InRange(clip.Value.Max, clip.Value.Min, 1d);
    }
}
