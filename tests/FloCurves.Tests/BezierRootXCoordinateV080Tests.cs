using System.Globalization;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class BezierRootXCoordinateV080Tests
{
    [Fact]
    public void ReturnsPinnedXCoordinatesForNonuniformAndDescendingControlAbscissas()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "bezier-roots-x-coordinates-0.8.0.csv");
        var rows = File.ReadAllLines(path);
        Assert.Equal("case_id,control_x,control_y,roots", rows[0]);
        var cases = rows.Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(6, cases.Length);
        Assert.Equal(new[] { "affine_line", "nonuniform_cubic", "descending_cubic", "offset_cubic", "alternating_six", "irregular_eight" },
            cases.Select(fields => fields[0]));

        foreach (var fields in cases)
        {
            Assert.Equal(4, fields.Length);
            var x = fields[1].Split(';').Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            var y = fields[2].Split(';').Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(x.Length, y.Length);
            var controls = x.Select((value, index) => new Coord2(value, y[index])).ToArray();
            var expected = fields[3].Length == 0
                ? Array.Empty<double>()
                : fields[3].Split(';').Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            var actual = BezierAlgorithms.FindBezierRoots(controls);

            Assert.Equal(expected.Length, actual.Count);
            for (var index = 0; index < expected.Length; index++)
            {
                if (double.IsNaN(expected[index]))
                    Assert.True(double.IsNaN(actual[index]), $"Case {fields[0]} expected NaN but returned [{string.Join(", ", actual)}].");
                else
                    Assert.InRange(Math.Abs(expected[index] - actual[index]), 0d, 1e-6d);
            }
        }
    }
}