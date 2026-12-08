using FloCurves.Geometry;
using BezierAlgorithms = FloCurves.V0_8_0.Bezier.BezierAlgorithms;

namespace FloCurves.Tests;

public class BezierBoundsOutputV080Tests
{
    [Fact]
    public void CubicBoundingBoxPreservesCallerSelectedBoundingBoxType()
    {
        var start = new Coord2(0d, 0d);
        var control1 = new Coord2(0d, 10d);
        var control2 = new Coord2(10d, 10d);
        var end = new Coord2(10d, 0d);

        var tuple = BezierAlgorithms.BoundingBox4(start, control1, control2, end);
        var custom = BezierAlgorithms.BoundingBox4<CustomBounds<Coord2>, Coord2>(
            start, control1, control2, end);

        Assert.Equal(tuple.Min, custom.Min);
        Assert.Equal(tuple.Max, custom.Max);
    }

    private readonly record struct CustomBounds<TPoint>(TPoint Min, TPoint Max)
        : IBoundingBox<CustomBounds<TPoint>, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        public static CustomBounds<TPoint> FromMinMax(TPoint min, TPoint max) => new(min, max);
    }
}
