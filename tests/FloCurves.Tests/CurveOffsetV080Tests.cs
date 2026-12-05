using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOffsetV080Tests
{
    [Fact]
    public void LmsSamplingKeepsStartTangentAndOffsetsArcEndpoint()
    {
        var source = new Circle<Coord2>(new(0d, 0d), 100d).Arc(0d, Math.PI / 2d).ToBezierCurve();
        var offset = CurveOffset.OffsetLmsSampling(source, _ => 10d, _ => 0d, 20, 0.01d);
        Assert.NotNull(offset);
        Assert.NotEmpty(offset!);

        var sourceTangent = source.TangentAtPos(0d).ToUnitVector();
        var offsetTangent = offset![0].TangentAtPos(0d).ToUnitVector();
        Assert.InRange(sourceTangent.DistanceTo(offsetTangent), 0d, 0.01d);

        var expectedEnd = source.PointAtPos(1d) + source.NormalAtPos(1d).ToUnitVector() * 10d;
        Assert.InRange(offset[^1].EndPoint.DistanceTo(expectedEnd), 0d, 0.01d);
    }

    [Fact]
    public void DefaultOffsetUsesLmsSamplingAndInvalidSubdivisionCountReturnsNull()
    {
        var source = new Circle<Coord2>(new(0d, 0d), 20d).Arc(0d, Math.PI / 2d).ToBezierCurve();
        Assert.NotEmpty(CurveOffset.Offset(source, 3d, 7d));
        Assert.Null(CurveOffset.OffsetLmsSampling(source, _ => 1d, _ => 0d, 1, 0.1d));
    }
}
