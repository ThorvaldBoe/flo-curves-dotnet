using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class DynRayCastContourV080Tests
{
    [Fact]
    public void DynamicRayCastAliasPreservesDelegateScaleAndCloneBehavior()
    {
        Func<double, IReadOnlyList<Interval1D>> cast = y => [new Interval1D(y, y + 2d)];
        var contour = new DynRayCastContour(cast, new ContourSize(10, 10));

        Assert.Equal(new[] { new Interval1D(1d, 3d) }, contour.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(2d, 4d) }, contour.WithScale(2d).InterceptsOnLine(1d));
        Assert.Equal(contour.InterceptsOnLine(1d), contour.Clone().InterceptsOnLine(1d));
        Assert.Equal(contour.InterceptsOnLine(1d), contour.Clone(source => source).InterceptsOnLine(1d));
    }
}
