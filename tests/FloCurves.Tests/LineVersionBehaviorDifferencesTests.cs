using FloCurves;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class LineVersionBehaviorDifferencesTests
{
    [Fact]
    public void PosForPointPreservesThePinnedVersionDifferenceForOffLinePoints()
    {
        var start = new Coord2(2d, 3d);
        var end = new Coord2(7d, 6d);
        var probe = new Coord2(2d, 100d);
        var line031 = new FloCurves.V0_3_1.Line.Line<Coord2>(start, end);
        var line080 = new FloCurves.V0_8_0.Line.Line<Coord2>(start, end);

        // 0.3.1 uses the first varying line coordinate even when the point's
        // offset on that coordinate is zero. 0.8.0 skips it and uses Y.
        Assert.Equal(0d, line031.PosForPoint(probe));
        Assert.Equal(97d / 3d, line080.PosForPoint(probe), 12);
    }

    [Fact]
    public void WhichSidePreservesRustPositiveZeroSignumInBothBaselines()
    {
        var line031 = new FloCurves.V0_3_1.Line.Line<Coord2>(new(0d, 0d), new(1d, 0d));
        var line080 = new FloCurves.V0_8_0.Line.Line<Coord2>(new(0d, 0d), new(1d, 0d));
        var collinearPoint = new Coord2(5d, 0d);

        Assert.Equal(1, line031.WhichSide(collinearPoint));
        Assert.Equal(1, line080.WhichSide(collinearPoint));
    }
}
