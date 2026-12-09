using System.Globalization;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveLengthV080BoundaryTests
{
    [Fact]
    public void AdaptiveLengthMatchesPinnedRustAtErrorThresholdAndExceptionalBoundaries()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 1d), new(1d, 1d)), new(1d, 0d));
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-length-boundaries-0.8.0.csv"));
        Assert.Equal(6, fixture.Length);
        Assert.Equal(new[] { "negative", "zero", "minimum_below", "minimum", "minimum_above", "positive_infinity" },
            fixture.Select(line => line.Split(',')[0]));

        foreach (var row in fixture)
        {
            var fields = row.Split(',');
            Assert.Equal(3, fields.Length);
            var maxError = BitConverter.UInt64BitsToDouble(ulong.Parse(fields[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
            var expected = BitConverter.UInt64BitsToDouble(ulong.Parse(fields[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
            Assert.InRange(Math.Abs(curve.CurveLength(maxError) - expected), 0d, 1e-9d);
            Assert.Equal(curve.CurveLength(maxError), curve.EstimateLength(maxError));
        }
    }
}
