using FloCurves.Supplemental.V0_3_1.Geometry;
using FloCurves;
using FloCurves.V0_3_1.Geometry;

namespace FloCurves.Tests;

public class Coord3V031Tests
{
    [Fact]
    public void Coordinate3ParticipatesInGenericCurveOperations()
    {
        var start = new Coord3(1d, 2d, 3d);
        var control1 = new Coord3(2d, 4d, 6d);
        var control2 = new Coord3(4d, 6d, 8d);
        var end = new Coord3(7d, 8d, 9d);
        var curve = FloCurves.V0_3_1.Bezier.Curve<Coord3>.FromPoints(start, (control1, control2), end);

        Assert.Equal((nuint)3, Coord3.ComponentCount);
        Assert.Equal(6d, Coord3.FromComponents(stackalloc double[3] { 5d, 6d, 6d }).GetComponent(2));
        Assert.Equal(end, curve.PointAtPos(1d));
        Assert.Equal(14d, start.Dot(start));
    }
}
