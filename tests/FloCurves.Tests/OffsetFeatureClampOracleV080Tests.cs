using System.Globalization;
using FloCurves.Geometry;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetFeatureClampOracleV080Tests
{
    [Fact]
    public void ScalingFeatureSplitBoundariesMatchPinnedRust()
    {
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "offset-feature-clamp-0.8.0-rust.csv"))
            .Select(line => line.Split(','))
            .ToArray();
        var featureRows = rows.Where(row => row[0] == "feature")
            .ToDictionary(row => row[1], row => Parse(row[2]), StringComparer.Ordinal);
        var caseRows = rows.Where(row => row[0] == "case")
            .ToDictionary(row => row[1], row => row, StringComparer.Ordinal);
        var curveRows = rows.Where(row => row[0] == "curve")
            .GroupBy(row => row[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray(),
                StringComparer.Ordinal);

        var cases = new[]
        {
            (Name: "start_below", P1: new Coord2(0.63791490493020397d, -1.44990554983935205d),
                P2: new Coord2(1.36233569312863700d, -3.09661067407420409d),
                Split: (Func<double, bool>)(t => t > 0.0001d)),
            (Name: "start_above", P1: new Coord2(1.22227831106487539d, -0.16747615332819299d),
                P2: new Coord2(1.35264240546362569d, -0.18535802632079790d),
                Split: (Func<double, bool>)(t => t > 0.0001d)),
            (Name: "start_adjacent_below", P1: new Coord2(1.22227831106487539d, -0.16748132601572824d),
                P2: new Coord2(1.35264240546362569d, -0.18535802632079790d),
                Split: (Func<double, bool>)(t => t > 0.0001d)),
            (Name: "start_adjacent_above", P1: new Coord2(1.22227831106487539d, -0.16748132601572821d),
                P2: new Coord2(1.35264240546362569d, -0.18535802632079790d),
                Split: (Func<double, bool>)(t => t > 0.0001d)),
            (Name: "start_equal", P1: new Coord2(0d, 1d),
                P2: new Coord2(1d, 1d),
                Split: (Func<double, bool>)(t => t > 0.0001d)),
            (Name: "start_ulp_below", P1: new Coord2(0d, 1d),
                P2: new Coord2(1d, 1d),
                Split: (Func<double, bool>)(t => t > 0.0001d)),
            (Name: "start_ulp_above", P1: new Coord2(0d, 1d),
                P2: new Coord2(1d, 1d),
                Split: (Func<double, bool>)(t => t > 0.0001d)),
            (Name: "end_below", P1: new Coord2(1.61642551638785825d, 0.67050817696899090d),
                P2: new Coord2(1.48851348909441450d, 0.53147330907909662d),
                Split: (Func<double, bool>)(t => t < 0.9999d)),
            (Name: "end_equal", P1: new Coord2(1.61642551638785825d, 0.67052508672741051d),
                P2: new Coord2(1.48851348909441450d, 0.53147330907909662d),
                Split: (Func<double, bool>)(t => t < 0.9999d)),
            (Name: "end_above", P1: new Coord2(1.19778308204111772d, 0.39662864590117941d),
                P2: new Coord2(1.10708971906780063d, 0.21484163898357833d),
                Split: (Func<double, bool>)(t => t < 0.9999d)),
            (Name: "end_ulp_below", P1: new Coord2(0d, 1d),
                P2: new Coord2(1d, 1d),
                Split: (Func<double, bool>)(t => t < 0.9999d)),
            (Name: "end_ulp_above", P1: new Coord2(0d, 1d),
                P2: new Coord2(1d, 1d),
                Split: (Func<double, bool>)(t => t < 0.9999d))
        };

        Assert.Equal(cases.Length, featureRows.Count);
        Assert.Equal(cases.Length, caseRows.Count);
        Assert.Equal(cases.Length, curveRows.Count);
        foreach (var item in cases)
        {
            var endY = item.Name switch
            {
                "start_ulp_below" => 100000000.00000001d,
                "start_ulp_above" => 99999999.99999994d,
                _ => 100000000d
            };
            var end = item.Name switch
            {
                "start_equal" or "start_ulp_below" or "start_ulp_above" => new Coord2(3d, endY),
                "end_ulp_below" => new Coord2(2.9998999899925347d, 1.000200020002d),
                "end_ulp_above" => new Coord2(2.9998999899969756d, 1.000200020002d),
                _ => new Coord2(1d, 0d)
            };
            var curve = V080.Curve<Coord2>.FromPoints(new(0d, 0d), (item.P1, item.P2), end);
            var features = V080.BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
            Assert.Equal("SingleInflectionPoint", features.Kind.ToString());
            AssertNear(featureRows[item.Name], features.FirstT, 1e-9d, $"{item.Name} feature t");
            if (item.Name == "start_equal") Assert.Equal(0.0001d, features.FirstT);
            if (item.Name == "start_ulp_below") Assert.Equal(Math.BitDecrement(0.0001d), features.FirstT);
            if (item.Name == "start_ulp_above") Assert.Equal(Math.BitIncrement(0.0001d), features.FirstT);
            if (item.Name == "end_ulp_below") Assert.Equal(Math.BitDecrement(0.9999d), features.FirstT);
            if (item.Name == "end_ulp_above") Assert.Equal(Math.BitIncrement(0.9999d), features.FirstT);
            Assert.Equal(item.Split(features.FirstT), item.Name is "start_above" or "start_adjacent_above" or "start_ulp_above" or "end_below" or "end_ulp_below");

            var caseRow = caseRows[item.Name];
            Assert.Equal(item.P1.X, Parse(caseRow[3]));
            Assert.Equal(item.P1.Y, Parse(caseRow[4]));
            Assert.Equal(item.P2.X, Parse(caseRow[5]));
            Assert.Equal(item.P2.Y, Parse(caseRow[6]));
            AssertNear(features.FirstT, Parse(caseRow[7]), 1e-9d, $"{item.Name} source feature t");

            var actual = V080.CurveOffset.OffsetScaling(curve, 0.25d, 1.5d);
            Assert.Equal(int.Parse(caseRow[2], CultureInfo.InvariantCulture), actual.Count);
            var expected = curveRows[item.Name];
            Assert.Equal(actual.Count, expected.Length);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
                var segment = actual[index];
                var coordinates = new[]
                {
                    segment.StartPoint.X, segment.StartPoint.Y,
                    segment.ControlPoints.Control1.X, segment.ControlPoints.Control1.Y,
                    segment.ControlPoints.Control2.X, segment.ControlPoints.Control2.Y,
                    segment.EndPoint.X, segment.EndPoint.Y
                };
                Assert.Equal(8, coordinates.Length);
                for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                    AssertNear(Parse(expected[index][coordinate + 3]), coordinates[coordinate], 1e-6d,
                        $"{item.Name}, segment {index}, coordinate {coordinate}");
            }
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, double tolerance, string field) =>
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"{field}: Rust={expected:R}, C#={actual:R}, tolerance={tolerance:R}.");
}
