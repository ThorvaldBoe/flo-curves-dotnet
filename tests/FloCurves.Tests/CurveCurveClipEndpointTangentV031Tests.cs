using FloCurves;
using V031 = FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveCurveClipEndpointTangentV031Tests
{
    [Fact]
    public void MatchesPinnedRustEndpointTangencyInBothOperandOrders()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-clip-endpoint-tangent-0.3.1.csv"))
            .ToDictionary(line => line.Split(',')[0], line => line.Split(','));
        var first = Curve(
            new(-1d, 0d), new(-2d / 3d, 0d), new(-1d / 3d, 0d), new(0d, 0d));
        var second = Curve(
            new(0d, 0d), new(1d / 3d, 0d), new(2d / 3d, 1d / 3d), new(1d, 1d));

        AssertHits("end-start", first, second);
        AssertHits("start-end", second, first);

        void AssertHits(string direction, V031.Curve<Coord2> curve1, V031.Curve<Coord2> curve2)
        {
            var fields = expected[direction];
            var expectedCount = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var actual = V031.BezierAlgorithms.CurveIntersectsCurveClip(curve1, curve2, 0.01d);
            Assert.Equal(expectedCount, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                var offset = 2 + index * 2;
                var firstT = double.Parse(fields[offset], System.Globalization.CultureInfo.InvariantCulture);
                var secondT = double.Parse(fields[offset + 1], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(Math.Abs(actual[index].FirstT - firstT), 0d, 1e-6d);
                Assert.InRange(Math.Abs(actual[index].SecondT - secondT), 0d, 1e-6d);
                Assert.InRange(curve1.PointAtPos(actual[index].FirstT).DistanceTo(curve2.PointAtPos(actual[index].SecondT)), 0d, 0.01d);
            }
        }

        static V031.Curve<Coord2> Curve(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end)
            => V031.Curve<Coord2>.FromPoints(start, (control1, control2), end);
    }
}
