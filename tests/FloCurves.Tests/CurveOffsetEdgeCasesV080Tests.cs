using FloCurves.Geometry;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Line;

namespace FloCurves.Tests;

public class CurveOffsetEdgeCasesV080Tests
{
    [Fact]
    public void LmsSampledArcOffsetPreservesEndTangent()
    {
        var source = new Circle<Coord2>(new(0d, 0d), 100d).Arc(0d, Math.PI / 2d).ToBezierCurve();
        var offset = CurveOffset.OffsetLmsSampling(source, _ => 10d, _ => 0d, 20, 0.01d);
        Assert.NotNull(offset);
        Assert.NotEmpty(offset!);

        var sourceTangent = source.TangentAtPos(1d).ToUnitVector();
        var offsetTangent = offset![^1].TangentAtPos(1d).ToUnitVector();
        Assert.InRange(sourceTangent.DistanceTo(offsetTangent), 0d, 0.01d);
    }

    [Fact]
    public void EndpointNormalsOfLineLikeCurveDoNotIntersect()
    {
        var source = Curve<Coord2>.FromPoints(new(163d, 579d),
            (new(163d, 579d), new(405d, 684d)), new(405d, 684d));
        var startNormal = source.NormalAtPos(0d).ToUnitVector();
        var endNormal = source.NormalAtPos(1d).ToUnitVector();

        Assert.False(LineOperations.TryRayIntersection(source.StartPoint, source.StartPoint + startNormal,
            source.EndPoint, source.EndPoint + endNormal, out _));
    }
}
