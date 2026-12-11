using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveOffsetV031Tests
{
    [Fact]
    public void StraightCurveGetsConstantNormalOffset()
    {
        var source = Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(3d, 0d), new Coord2(7d, 0d)), new(10d, 0d));
        var offset = Assert.Single(CurveOffset.Offset(source, 3d, 3d));
        Assert.InRange(offset.StartPoint.DistanceTo(new Coord2(0d, 3d)), 0d, 0.001d);
        Assert.InRange(offset.EndPoint.DistanceTo(new Coord2(10d, 3d)), 0d, 0.001d);
        Assert.InRange(offset.PointAtPos(0.5d).DistanceTo(new Coord2(5d, 3d)), 0d, 0.01d);
    }

    [Fact]
    public void StraightCurveInterpolatesDifferentEndpointOffsets()
    {
        var source = Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(3d, 0d), new Coord2(7d, 0d)), new(10d, 0d));
        var offset = Assert.Single(CurveOffset.Offset(source, 3d, 7d));
        Assert.InRange(offset.StartPoint.DistanceTo(new Coord2(0d, 3d)), 0d, 0.001d);
        Assert.InRange(offset.EndPoint.DistanceTo(new Coord2(10d, 7d)), 0d, 0.001d);
        Assert.InRange(offset.PointAtPos(0.5d).DistanceTo(new Coord2(5d, 5d)), 0d, 0.01d);
    }

    [Fact]
    public void CurvedOffsetReturnsOrderedSegmentsWithPinnedEndpoints()
    {
        var source = Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(0d, 10d), new Coord2(10d, 10d)), new(10d, 0d));
        var offset = CurveOffset.Offset(source, 2d, 2d);
        Assert.NotEmpty(offset);
        Assert.InRange(offset[0].StartPoint.DistanceTo(new Coord2(-2d, 0d)), 0d, 0.01d);
        Assert.InRange(offset[^1].EndPoint.DistanceTo(new Coord2(12d, 0d)), 0d, 0.01d);
        for (var index = 1; index < offset.Count; index++)
            Assert.InRange(offset[index - 1].EndPoint.DistanceTo(offset[index].StartPoint), 0d, 0.01d);
    }

    [Fact]
    public void OffsetRejectsNonFiniteCurveCoordinatesBeforeSubdivision()
    {
        var cases = new[]
        {
            Curve<Coord2>.FromPoints(new(0d, 0d), (new(3d, double.NaN), new(7d, 0d)), new(10d, 0d)),
            Curve<Coord2>.FromPoints(new(0d, 0d), (new(3d, 0d), new(7d, double.NaN)), new(10d, 0d)),
            Curve<Coord2>.FromPoints(new(0d, 0d), (new(double.PositiveInfinity, 0d), new(7d, 0d)), new(10d, 0d)),
            Curve<Coord2>.FromPoints(new(0d, 0d), (new(3d, 0d), new(7d, double.NegativeInfinity)), new(10d, 0d)),
            Curve<Coord2>.FromPoints(new(double.PositiveInfinity, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, 0d)),
            Curve<Coord2>.FromPoints(new(0d, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, double.NegativeInfinity))
        };

        foreach (var curve in cases)
        {
            var concreteException = Assert.Throws<ArgumentException>(() => CurveOffset.Offset(curve, 1d, 2d));
            Assert.Equal("curve", concreteException.ParamName);

            var genericException = Assert.Throws<ArgumentException>(() =>
                CurveOffset.Offset<Curve<Coord2>, Coord2>(curve, 1d, 2d));
            Assert.Equal("curve", genericException.ParamName);
        }
    }
}
