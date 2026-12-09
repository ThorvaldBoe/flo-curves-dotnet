using FloCurves;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveCurveClipInflectionContactV080Tests
{
    [Fact]
    public void MatchesPinnedRustInflectionContactInBothOperandOrders()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-clip-inflection-contact-0.8.0.csv"))
            .ToDictionary(line => line.Split(',')[0], line => line.Split(','));
        var inflection = Curve(
            new(-1d, -1d), new(-1d / 3d, 1d), new(1d / 3d, -1d), new(1d, 1d));
        var tangent = Curve(
            new(-1d, 0d), new(-1d / 3d, 0d), new(1d / 3d, 0d), new(1d, 0d));

        AssertHits("forward", inflection, tangent);
        AssertHits("reverse", tangent, inflection);

        void AssertHits(string direction, V080.Curve<Coord2> first, V080.Curve<Coord2> second)
        {
            var fields = expected[direction];
            var expectedCount = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var actual = V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d);
            Assert.Equal(expectedCount, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                var offset = 2 + index * 2;
                var firstT = double.Parse(fields[offset], System.Globalization.CultureInfo.InvariantCulture);
                var secondT = double.Parse(fields[offset + 1], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(Math.Abs(actual[index].FirstT - firstT), 0d, 1e-6d);
                Assert.InRange(Math.Abs(actual[index].SecondT - secondT), 0d, 1e-6d);
                Assert.InRange(first.PointAtPos(actual[index].FirstT).DistanceTo(second.PointAtPos(actual[index].SecondT)), 0d, 0.01d);
            }
        }

        static V080.Curve<Coord2> Curve(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end)
            => V080.Curve<Coord2>.FromPoints(start, (control1, control2), end);
    }
}
