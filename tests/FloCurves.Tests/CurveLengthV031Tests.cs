using System.Globalization;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveLengthV031Tests
{
    [Fact]
    public void EstimateLengthMatchesPinnedRustForParameterBoundariesAndDegenerateCurve()
    {
        var curve = Curve<Coord2>.FromPoints(
            new Coord2(0d, 0d),
            (new Coord2(1d, 3d), new Coord2(3d, -2d)),
            new Coord2(4d, 1d));
        var point = Curve<Coord2>.FromPoints(
            new Coord2(2d, -1d),
            (new Coord2(2d, -1d), new Coord2(2d, -1d)),
            new Coord2(2d, -1d));
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-estimate-length-rust-0.3.1.csv"))
            .Skip(1)
            .Select(line => line.Split(','))
            .ToArray();
        Assert.Equal(6, rows.Length);
        Assert.Equal(new[] { "zero", "partial", "unit", "above_unit", "negative", "degenerate" }, rows.Select(fields => fields[0]));

        foreach (var fields in rows)
        {
            Assert.Equal(3, fields.Length);
            var maxT = double.Parse(fields[1], CultureInfo.InvariantCulture);
            var expected = double.Parse(fields[2], CultureInfo.InvariantCulture);
            var sourceCurve = fields[0] == "degenerate" ? point : curve;

            Assert.InRange(Math.Abs(sourceCurve.EstimateLength(maxT) - expected), 0d, 1e-12d);
        }
    }
}
