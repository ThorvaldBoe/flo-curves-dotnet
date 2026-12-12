using System.Globalization;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class BezierRootHighDegreeV080Tests
{
    [Fact]
    public void AboveDegree24NonCenteredProfilesMatchPinnedRustResults()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "bezier-roots-high-degree-0.8.0.csv"));
        Assert.Equal("case_id,control_count,control_y,roots", fixture[0]);
        Assert.Equal(13, fixture.Length);

        for (var index = 0; index < fixture.Length - 1; index++)
        {
            var fields = fixture[index + 1].Split(',');
            Assert.Equal(4, fields.Length);
            Assert.Equal($"case{index}", fields[0]);
            var values = fields[2].Split(';').Select(Parse).ToArray();
            Assert.Equal(int.Parse(fields[1], CultureInfo.InvariantCulture), values.Length);
            Assert.True(values.Length - 1 > 24, $"case{index} must exceed degree 24");
            var controls = values.Select((value, i) => new Coord2((double)i / (values.Length - 1), value)).ToArray();
            var expected = fields[3].Length == 0 ? Array.Empty<double>() : fields[3].Split(';').Select(Parse).ToArray();
            var actual = BezierAlgorithms.FindBezierRoots(controls);

            Assert.Equal(expected.Length, actual.Count);
            for (var rootIndex = 0; rootIndex < expected.Length; rootIndex++)
                Assert.InRange(Math.Abs(actual[rootIndex] - expected[rootIndex]), 0d, 1e-6d);
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}