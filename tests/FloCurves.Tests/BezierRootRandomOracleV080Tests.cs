using System.Globalization;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class BezierRootRandomOracleV080Tests
{
    [Fact]
    public void RandomizedControlPolygonsMatchPinnedRustRootResults()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "bezier-roots-random-0.8.0.csv"));
        Assert.Equal("case_id,control_count,control_y,roots", fixture[0]);
        var cases = fixture.Skip(1).ToArray();
        Assert.Equal(2560, cases.Length);

        for (var caseIndex = 0; caseIndex < cases.Length; caseIndex++)
        {
            var row = cases[caseIndex];
            var fields = row.Split(',');
            Assert.Equal(4, fields.Length);
            Assert.Equal($"case{caseIndex}", fields[0]);
            var values = fields[2].Split(';').Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            var expectedCount = int.Parse(fields[1], CultureInfo.InvariantCulture);
            Assert.Equal(expectedCount, values.Length);
            var controls = values.Select((value, index) =>
                new Coord2((double)index / (values.Length - 1), value)).ToArray();
            var expectedRoots = fields[3].Length == 0
                ? Array.Empty<double>()
                : fields[3].Split(';').Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            var actualRoots = BezierAlgorithms.FindBezierRoots(controls);

            Assert.Equal(expectedRoots.Length, actualRoots.Count);
            for (var index = 0; index < expectedRoots.Length; index++)
                Assert.InRange(Math.Abs(actualRoots[index] - expectedRoots[index]), 0d, 1e-6d);
        }
    }
}
