using FloCurves;
using System.Globalization;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Offset031 = FloCurves.V0_3_1.Bezier.CurveOffset;
using Offset080 = FloCurves.V0_8_0.Bezier.CurveOffset;

namespace FloCurves.Tests;

public class OffsetSmallAsymmetricRustOracleTests
{
    [Fact]
    public void AsymmetricOffsetMatchesBothRustBaselinesThroughUnderflowScales()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "offset-small-asymmetric-stress.csv"));
        var cases = new Dictionary<(string Version, string Scale), OracleCase>();
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            if (fields[0] == "case")
                cases.Add((fields[1], fields[2]), new OracleCase(int.Parse(fields[3], CultureInfo.InvariantCulture)));
            else if (fields[0] == "curve")
                cases[(fields[1], fields[2])].Curves.Add((int.Parse(fields[3], CultureInfo.InvariantCulture),
                    fields.Skip(4).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray()));
        }

        Assert.Equal(12, cases.Count);
        foreach (var ((version, scaleText), expected) in cases)
        {
            var scale = double.Parse(scaleText, CultureInfo.InvariantCulture);
            double[] coordinates;
            int count;
            if (version == "0.3.1")
            {
                var source = Curve031.FromPoints(new(0d, 0d), (new(scale, 4d * scale), new(-scale, 3d * scale)), new(2d * scale, 0d));
                var actual = Offset031.Offset(source, 0.1d * scale, 0.5d * scale);
                count = actual.Count;
                var curve = actual[0];
                coordinates = [curve.StartPoint.X, curve.StartPoint.Y, curve.ControlPoints.Control1.X,
                    curve.ControlPoints.Control1.Y, curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y];
            }
            else
            {
                var source = Curve080.FromPoints(new(0d, 0d), (new(scale, 4d * scale), new(-scale, 3d * scale)), new(2d * scale, 0d));
                var actual = Offset080.Offset(source, 0.1d * scale, 0.5d * scale);
                count = actual.Count;
                var curve = actual[0];
                coordinates = [curve.StartPoint.X, curve.StartPoint.Y, curve.ControlPoints.Control1.X,
                    curve.ControlPoints.Control1.Y, curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y];
            }

            Assert.Equal(expected.Count, count);
            Assert.Single(expected.Curves);
            Assert.Equal(0, expected.Curves[0].Segment);
            Assert.Equal(8, expected.Curves[0].Points.Length);
            for (var index = 0; index < coordinates.Length; index++)
            {
                var expectedValue = expected.Curves[0].Points[index];
                var actualValue = coordinates[index];
                if (double.IsNaN(expectedValue))
                    Assert.True(double.IsNaN(actualValue), $"{version} scale {scaleText}, coordinate {index}: expected NaN, got {actualValue:R}");
                else
                    Assert.Equal(expectedValue, actualValue);
            }
        }
    }

    private sealed class OracleCase(int count)
    {
        public int Count { get; } = count;
        public List<(int Segment, double[] Points)> Curves { get; } = [];
    }
}
