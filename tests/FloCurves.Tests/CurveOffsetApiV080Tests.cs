using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOffsetApiV080Tests
{
    [Fact]
    public void GenericOffsetOverloadReturnsTheCallerSelectedCurveFactoryType()
    {
        var start = new Coord2(0d, 0d);
        var controls = (new Coord2(1d, 2d), new Coord2(2d, 2d));
        var end = new Coord2(3d, 0d);
        var builtIn = Curve<Coord2>.FromPoints(start, controls, end);
        var custom = FactoryCurve.FromPoints(start, controls, end);

        var expected = CurveOffset.Offset(builtIn, 2d, 4d);
        IReadOnlyList<FactoryCurve> actual = CurveOffset.Offset<FactoryCurve, Coord2>(custom, 2d, 4d);

        Assert.NotEmpty(expected);
        Assert.Equal(expected.Count, actual.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            AssertPoint(expected[index].StartPoint, actual[index].StartPoint);
            AssertPoint(expected[index].ControlPoints.Control1, actual[index].ControlPoints.Control1);
            AssertPoint(expected[index].ControlPoints.Control2, actual[index].ControlPoints.Control2);
            AssertPoint(expected[index].EndPoint, actual[index].EndPoint);
        }
    }

    private static void AssertPoint(Coord2 expected, Coord2 actual)
    {
        Assert.InRange(Math.Abs(expected.X - actual.X), 0d, 1e-6d);
        Assert.InRange(Math.Abs(expected.Y - actual.Y), 0d, 1e-6d);
    }

    private readonly struct FactoryCurve : IBezierCurveFactory<FactoryCurve, Coord2>
    {
        private FactoryCurve(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

        public Coord2 StartPoint { get; }
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; }
        public Coord2 EndPoint { get; }

        public FactoryCurve Clone() => this;

        public static FactoryCurve FromPoints(Coord2 startPoint,
            (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(startPoint, controlPoints, endPoint);
    }
}
