using FloCurves.Supplemental.V0_3_1.Vectorize;
using FloCurves.Supplemental.V0_3_1.Rasterize;
using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Tests;

public class ContourUsizeParityV031Tests
{
    [Fact]
    public void SupplementalContourValuesPreserveValuesBeyondInt32()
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
            beyondInt32, 1, _ => Array.Empty<Interval1D>(), _ => Array.Empty<Interval1D>()));
    }
}
