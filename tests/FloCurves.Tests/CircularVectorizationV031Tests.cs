using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public sealed class CircularVectorizationV031Tests
{
    [Fact]
    public void CircularDistanceFieldExposesVersionedGeometryAndBothInterceptAxes()
    {
        var field = CircularDistanceField.WithRadius(10d);

        Assert.Equal(10d, field.Radius);
        Assert.Equal(11d, field.CenterX);
        Assert.Equal(11d, field.CenterY);
        Assert.Equal(new ContourSize(23, 23), field.Size);
        Assert.Equal(-10d, field.DistanceAtPoint(new ContourPosition(11, 11)));
        Assert.Equal(new[] { new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(11d, 11d) }, field.InterceptsOnLine(1d));
        Assert.Equal(field.InterceptsOnLine(11d), field.InterceptsOnColumn(11d));
    }

    [Fact]
    public void CircularBrushCreatesAVersionedDaubAndPosition()
    {
        IDaubBrush<CircularDistanceField> brush = new CircularBrush();
        var result = brush.CreateDaub(50.5d, 40.5d, 5d);

        Assert.NotNull(result);
        Assert.Equal(new ContourPosition(43, 33), result.Value.Position);
        Assert.Equal(5d, result.Value.Daub.Radius);
    }

    [Fact]
    public void DaubDistanceFieldCombinesVersionedBrushFields()
    {
        var daub = CircularDistanceField.WithRadius(2d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([(daub, new ContourPosition(2, 2))]);

        Assert.Equal(new ContourSize(9, 9), field.Size);
        Assert.Equal(-2d, field.DistanceAtPoint(new ContourPosition(5, 5)));
        Assert.Equal(new[] { new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(3d, 7d) }, field.InterceptsOnLine(5d));
        Assert.Equal(new[] { new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(3d, 7d) }, field.InterceptsOnColumn(5d));
    }
}
