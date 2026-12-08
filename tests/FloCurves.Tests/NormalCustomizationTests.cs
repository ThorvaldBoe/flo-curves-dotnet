using FloCurves;
using FloCurves.Geometry;
using PointV031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Tests.NormalCustomizationTests.CustomNormalPoint>;
using PointV080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Tests.NormalCustomizationTests.CustomNormalPoint>;

namespace FloCurves.Tests;

public class NormalCustomizationTests
{
    [Fact]
    public void BothBaselinesDispatchThroughTheCoordinateNormalStrategy()
    {
        var start = new CustomNormalPoint(0d, 0d);
        var controls = (new CustomNormalPoint(1d, 0d), new CustomNormalPoint(2d, 0d));
        var end = new CustomNormalPoint(3d, 0d);
        var curve031 = PointV031.FromPoints(start, controls, end);
        var curve080 = PointV080.FromPoints(start, controls, end);

        var normal031 = FloCurves.V0_3_1.Bezier.CurveGeometryExtensions.NormalAtPos(curve031, 0.5d);
        var normal080 = FloCurves.V0_8_0.Bezier.CurveGeometryExtensions.NormalAtPos(curve080, 0.5d);

        Assert.Equal(new CustomNormalPoint(1.5d, -3d), normal031);
        Assert.Equal(new CustomNormalPoint(1.5d, -3d), normal080);
    }

    public readonly record struct CustomNormalPoint(double X, double Y) : IVectorCoordinate2D<CustomNormalPoint>
    {
        public static nuint ComponentCount => (nuint)2;
        public static CustomNormalPoint Origin => new(0d, 0d);
        public static CustomNormalPoint FromComponents(ReadOnlySpan<double> components) => new(components[0], components[1]);
        public static CustomNormalPoint FromBiggestComponents(CustomNormalPoint first, CustomNormalPoint second)
            => new(Math.Max(first.X, second.X), Math.Max(first.Y, second.Y));
        public static CustomNormalPoint FromSmallestComponents(CustomNormalPoint first, CustomNormalPoint second)
            => new(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y));
        public double GetComponent(nuint index) => index switch
        {
            0 => X,
            1 => Y,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        public static CustomNormalPoint ToNormal(CustomNormalPoint point, CustomNormalPoint tangent)
            => new(point.X, -tangent.X);
        public static CustomNormalPoint operator +(CustomNormalPoint first, CustomNormalPoint second)
            => new(first.X + second.X, first.Y + second.Y);
        public static CustomNormalPoint operator -(CustomNormalPoint first, CustomNormalPoint second)
            => new(first.X - second.X, first.Y - second.Y);
        public static CustomNormalPoint operator *(CustomNormalPoint point, double scale)
            => new(point.X * scale, point.Y * scale);
    }
}
