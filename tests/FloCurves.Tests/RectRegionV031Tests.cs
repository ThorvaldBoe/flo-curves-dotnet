using FloCurves.Supplemental.V0_3_1.Geometry;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public sealed class RectRegionV031Tests
{
    [Fact]
    public void BoundsSlicesAndContourQueriesDescribeTheRectangleUnion()
    {
        var region = RectRegion.FromBounds<Coord2>([
            Box(0d, 0d, 15d, 10d),
            Box(10d, 0d, 30d, 10d),
            Box(0d, 20d, 10d, 30d)
        ]);

        Assert.Equal(Box(0d, 0d, 30d, 30d), region.Bounds<Coord2>());
        Assert.Equal(new Interval1D(0d, 10d), region.Slices[0].YRange);
        Assert.Equal(new[] { new Interval1D(0d, 30d) }, region.Slices[0].XRanges);
        Assert.Equal(new[] { new Interval1D(0d, 30d) }, region.InterceptsOnLine(5d));
        Assert.Equal(new[] { new Interval1D(0d, 10d) }, region.InterceptsOnLine(25d));
        Assert.Empty(region.InterceptsOnLine(10d));
    }

    [Fact]
    public void MergedRegionCanFeedTheVersionedRangeContour()
    {
        var region = RectRegion.FromBounds<Coord2>([Box(0d, 0d, 10d, 10d)]);
        region.MergeWith(RectRegion.FromBounds<Coord2>([Box(20d, 0d, 30d, 10d)]));
        var contour = RangeContour.FromContour(region);

        Assert.Equal(new[] { new Interval1D(0d, 10d), new Interval1D(20d, 30d) }, contour.InterceptsOnLine(5d));
        Assert.Equal(2, region.ToBoundingBoxes<Coord2>().Count());
    }

    private static FloCurves.Geometry.Bounds<Coord2> Box(double minX, double minY, double maxX, double maxY)
        => new(new Coord2(minX, minY), new Coord2(maxX, maxY));
}
