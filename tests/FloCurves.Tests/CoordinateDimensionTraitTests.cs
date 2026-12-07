using FloCurves;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class CoordinateDimensionTraitTests
{
    [Fact]
    public void AccessorOnlyTwoDimensionalCoordinateDoesNotRequireVectorArithmetic()
    {
        var coordinate = new AccessorOnly2D(1.25d, -3.5d);

        Assert.Equal((1.25d, -3.5d), coordinate.Coords());
        Assert.IsAssignableFrom<ICoordinate2D<AccessorOnly2D>>(coordinate);
        Assert.False(typeof(ICoordinate<>).IsAssignableFrom(typeof(AccessorOnly2D)));
    }

    [Fact]
    public void AccessorOnlyThreeDimensionalCoordinateDoesNotRequireVectorArithmetic()
    {
        var coordinate = new AccessorOnly3D(1.25d, -3.5d, 7d);

        Assert.Equal(1.25d, coordinate.X);
        Assert.Equal(-3.5d, coordinate.Y);
        Assert.Equal(7d, coordinate.Z);
        Assert.IsAssignableFrom<ICoordinate3D<AccessorOnly3D>>(coordinate);
        Assert.False(typeof(ICoordinate<>).IsAssignableFrom(typeof(AccessorOnly3D)));
    }

    private readonly struct AccessorOnly2D(double x, double y) : ICoordinate2D<AccessorOnly2D>
    {
        public double X { get; } = x;
        public double Y { get; } = y;
    }

    private readonly struct AccessorOnly3D(double x, double y, double z) : ICoordinate3D<AccessorOnly3D>
    {
        public double X { get; } = x;
        public double Y { get; } = y;
        public double Z { get; } = z;
    }
}
