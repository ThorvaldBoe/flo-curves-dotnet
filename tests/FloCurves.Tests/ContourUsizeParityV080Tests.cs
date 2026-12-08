using FloCurves.V0_8_0.Vectorize;
using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class ContourUsizeParityV080Tests
{
    [Fact]
    public void ContourDimensionsAndPositionsPreserveValuesBeyondInt32()
    {
        var beyondInt32 = (nuint)int.MaxValue + 1;

        Assert.Equal(beyondInt32, new ContourSize(beyondInt32, 1).Width);
        Assert.Equal(beyondInt32, new ContourPosition(beyondInt32, 1).X);
    }

    [Fact]
    public void SignedConvenienceConstructorsRejectNegativeValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ContourSize(-1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ContourPosition(-1, 1));
    }

    [Fact]
    public void RasterAllocationRejectsUsizeDimensionsOutsideTheDotNetIndexRange()
    {
        var beyondInt32 = (nuint)int.MaxValue + 1;

        Assert.Throws<ArgumentOutOfRangeException>(() => MarchingParabolaDistanceField.FromIntercepts(
            beyondInt32, 1, _ => Array.Empty<FloCurves.V0_8_0.Geometry.Interval1D>(),
            _ => Array.Empty<FloCurves.V0_8_0.Geometry.Interval1D>()));
    }
}
