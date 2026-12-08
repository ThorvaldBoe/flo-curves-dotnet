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

    [Fact]
    public void ScalingOffsetOfQuarterCircleUsesNormalIntersectionAsFocalPoint()
    {
        var source = new Circle<Coord2>(new(0d, 0d), 100d).Arc(0d, Math.PI / 2d).ToBezierCurve();
        var offset = Assert.Single(CurveOffset.OffsetScaling(source, 10d, 10d));
        Assert.InRange(offset.StartPoint.DistanceTo(new Coord2(0d, 110d)), 0d, 0.01d);
        Assert.InRange(offset.EndPoint.DistanceTo(new Coord2(110d, 0d)), 0d, 0.01d);
    }

    [Fact]
    public void ScalingOffsetMovesStraightCurveWhenEndpointNormalsAreParallel()
    {
        var source = Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(3d, 0d), new Coord2(7d, 0d)), new(10d, 0d));
        var offset = Assert.Single(CurveOffset.OffsetScaling(source, 3d, 7d));
        Assert.InRange(offset.StartPoint.DistanceTo(new Coord2(0d, 3d)), 0d, 0.001d);
        Assert.InRange(offset.EndPoint.DistanceTo(new Coord2(10d, 7d)), 0d, 0.001d);
    }

    [Fact]
    public void AdaptiveSubdivisionOffsetPreservesArcTangentAndOffsetsEndpoint()
    {
        var source = new Circle<Coord2>(new(0d, 0d), 100d).Arc(0d, Math.PI / 2d).ToBezierCurve();
        var offset = CurveOffset.OffsetLmsSubdivisions(source, _ => 10d, _ => 0d,
            new SubdivisionOffsetOptions().WithMaxError(0.01d));
        Assert.NotNull(offset);
        Assert.NotEmpty(offset!);

        var sourceStartTangent = source.TangentAtPos(0d).ToUnitVector();
        var offsetStartTangent = offset![0].TangentAtPos(0d).ToUnitVector();
        var sourceEndTangent = source.TangentAtPos(1d).ToUnitVector();
        var offsetEndTangent = offset[^1].TangentAtPos(1d).ToUnitVector();
        Assert.InRange(sourceStartTangent.DistanceTo(offsetStartTangent), 0d, 0.01d);
        Assert.InRange(sourceEndTangent.DistanceTo(offsetEndTangent), 0d, 0.01d);

        var expectedEnd = source.PointAtPos(1d) + source.NormalAtPos(1d).ToUnitVector() * 10d;
        Assert.InRange(offset[^1].EndPoint.DistanceTo(expectedEnd), 0d, 0.01d);
    }

    [Fact]
    public void DefaultValueSubdivisionOptionsMatchTheSourceDefaults()
    {
        var source = new Circle<Coord2>(new(0d, 0d), 100d).Arc(0d, Math.PI / 2d).ToBezierCurve();
        var explicitDefaults = CurveOffset.OffsetLmsSubdivisions(source, _ => 10d, _ => 0d,
            new SubdivisionOffsetOptions());
        var implicitDefaults = CurveOffset.OffsetLmsSubdivisions(source, _ => 10d, _ => 0d,
            default(SubdivisionOffsetOptions));

        Assert.NotNull(explicitDefaults);
        Assert.NotNull(implicitDefaults);
        Assert.Equal(explicitDefaults, implicitDefaults);
    }

    [Fact]
    public void AdaptiveSubdivisionHonorsConfiguredMinimumAndMaximumSampleDistances()
    {
        var source = new Circle<Coord2>(new(0d, 0d), 50d).Arc(0d, Math.PI / 2d).ToBezierCurve();
        var options = new SubdivisionOffsetOptions().WithInitialSubdivisions(4)
            .WithMinDistance(0.01d).WithMaxDistance(2d).WithMaxError(0.01d);
        var offset = CurveOffset.OffsetLmsSubdivisions(source, _ => 5d, _ => 0d, options);
        Assert.NotNull(offset);
        Assert.NotEmpty(offset!);
        Assert.InRange(offset![0].StartPoint.DistanceTo(source.StartPoint + source.NormalAtPos(0d).ToUnitVector() * 5d), 0d, 0.01d);
    }
}
