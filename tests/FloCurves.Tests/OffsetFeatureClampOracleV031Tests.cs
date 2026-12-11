using System.Globalization;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetFeatureClampOracleV031Tests
{
    [Fact]
    public void LmsFeatureSplitBoundariesMatchPinnedTag()
    {
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "offset-feature-clamp-0.3.1-rust.csv"))
            .Select(line => line.Split(','))
            .ToArray();
        var featureRows = rows.Where(row => row[0] == "feature")
            .ToDictionary(row => row[1], row => Parse(row[2]), StringComparer.Ordinal);
        var caseRows = rows.Where(row => row[0] == "case")
            .ToDictionary(row => row[1], row => row, StringComparer.Ordinal);
        var curveRows = rows.Where(row => row[0] == "curve")
            .GroupBy(row => row[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key,
                group => group.OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray(),
                StringComparer.Ordinal);

        var cases = new[]
        {
            (Name: "lower_below", End: new Coord2(3d, 100000000.00000001d), T: Math.BitDecrement(0.0001d)),
            (Name: "lower_equal", End: new Coord2(3d, 100000000d), T: 0.0001d),
            (Name: "lower_above", End: new Coord2(3d, 99999999.99999994d), T: Math.BitIncrement(0.0001d)),
            (Name: "upper_below", End: new Coord2(2.9998999899925347d, 1.000200020002d), T: Math.BitDecrement(0.9999d)),
            (Name: "upper_equal", End: new Coord2(2.99989998999899976d, 1.000200020002d), T: 0.9999d),
            (Name: "upper_above", End: new Coord2(2.9998999899969756d, 1.000200020002d), T: Math.BitIncrement(0.9999d))
        };

        Assert.Equal(cases.Length, featureRows.Count);
        Assert.Equal(cases.Length, caseRows.Count);
        Assert.Equal(cases.Length, curveRows.Count);
        foreach (var item in cases)
        {
            var curve = V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(0d, 1d), new Coord2(1d, 1d)), item.End);
            var features = V031.BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
            Assert.Equal("SingleInflectionPoint", features.Kind.ToString());
            Assert.Equal(item.T, features.FirstT);
            Assert.Equal(item.T, featureRows[item.Name]);

            var caseRow = caseRows[item.Name];
            Assert.Equal(int.Parse(caseRow[2], CultureInfo.InvariantCulture), curveRows[item.Name].Length);
            Assert.Equal(0d, Parse(caseRow[3]));
            Assert.Equal(1d, Parse(caseRow[4]));
            Assert.Equal(1d, Parse(caseRow[5]));
            Assert.Equal(1d, Parse(caseRow[6]));
            Assert.Equal(item.End.X, Parse(caseRow[7]));
            Assert.Equal(item.End.Y, Parse(caseRow[8]));
            var actual = V031.CurveOffset.Offset(curve, 0.25d, 1.5d);
            var expected = curveRows[item.Name];
            Assert.Equal(expected.Length, actual.Count);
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
                for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                    Assert.True(Math.Abs(Parse(expected[index][coordinate + 3]) - coordinates[coordinate]) <= 1e-6d,
                        $"{item.Name}, segment {index}, coordinate {coordinate}: Rust={expected[index][coordinate + 3]}, C#={coordinates[coordinate]:R}.");
            }
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
