using FloCurves.Geometry;
using Bezier031 = FloCurves.V0_3_1.Bezier;
using Bezier080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveSectionFactoryTests
{
    [Fact]
    public void Version031SectionsCanReturnCallerSelectedCurveFactories()
    {
        var curve = Bezier031.Curve<Coord2>.FromPoints(
            new Coord2(0d, 0d), (new Coord2(1d, 3d), new Coord2(2d, -2d)), new Coord2(4d, 1d));
        var builtIn = new Bezier031.CurveSection<Coord2>(curve, 0.2d, 0.8d);
        AssertFactoryOperations(builtIn.StartPoint, builtIn.EndPoint,
            () => builtIn.Reverse<FactoryCurve>(), t => builtIn.Subdivide<FactoryCurve>(t));
        var generic = new Bezier031.CurveSection<Bezier031.Curve<Coord2>, Coord2>(curve, 0.2d, 0.8d);
        AssertFactoryOperations(generic.StartPoint, generic.EndPoint,
            () => generic.Reverse<FactoryCurve>(), t => generic.Subdivide<FactoryCurve>(t));
    }

    [Fact]
    public void Version080SectionsCanReturnCallerSelectedCurveFactories()
    {
        var curve = Bezier080.Curve<Coord2>.FromPoints(
            new Coord2(0d, 0d), (new Coord2(1d, 3d), new Coord2(2d, -2d)), new Coord2(4d, 1d));
        var builtIn = new Bezier080.CurveSection<Coord2>(curve, 0.2d, 0.8d);
        AssertFactoryOperations(builtIn.StartPoint, builtIn.EndPoint,
            () => builtIn.Reverse<FactoryCurve>(), t => builtIn.Subdivide<FactoryCurve>(t));
        var generic = new Bezier080.CurveSection<Bezier080.Curve<Coord2>, Coord2>(curve, 0.2d, 0.8d);
        AssertFactoryOperations(generic.StartPoint, generic.EndPoint,
            () => generic.Reverse<FactoryCurve>(), t => generic.Subdivide<FactoryCurve>(t));
    }

    private static void AssertFactoryOperations(Coord2 start, Coord2 end,
        Func<FactoryCurve> reverseCurve,
        Func<double, (FactoryCurve Left, FactoryCurve Right)> subdivide)
    {
        var reversed = reverseCurve();
        AssertPointClose(start, reversed.EndPoint);
        AssertPointClose(end, reversed.StartPoint);

        var (left, right) = subdivide(0.4d);
        AssertPointClose(start, left.StartPoint);
        AssertPointClose(left.EndPoint, right.StartPoint);
        AssertPointClose(end, right.EndPoint);
    }

    private static void AssertPointClose(Coord2 expected, Coord2 actual)
        => Assert.True(expected.DistanceTo(actual) < 1e-9d, $"Expected {expected}, got {actual}.");

    private readonly struct FactoryCurve :
        Bezier031.IBezierCurveFactory<FactoryCurve, Coord2>,
        Bezier080.IBezierCurveFactory<FactoryCurve, Coord2>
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
