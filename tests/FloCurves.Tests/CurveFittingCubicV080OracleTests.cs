using System.Globalization;
using FloCurves;
using Fitting = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFittingCubicV080OracleTests
{
    [WindowsLinuxFact]
    public void FitCurveCubicMatchesPinnedRustOutputs()
    {
        var fixture = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "fit-cubic-0.8.0-rust.csv"))
            .Select(line => line.Split(',')).ToArray();
        var cases = CurveFittingCubicV031OracleTests.Cases().ToArray();
        Assert.Equal(cases.Length, fixture.Count(row => row[0] == "case"));

        foreach (var data in cases)
        {
            var caseId = (int)data[0];
            var samples = (Coord2[])data[1];
            var startTangent = (Coord2)data[2];
            var endTangent = (Coord2)data[3];
            var maxError = (double)data[4];
            var actual = Fitting.FitCurveCubic<Coord2>(samples, startTangent, endTangent, maxError);
            var caseRow = Assert.Single(fixture.Where(row => row[0] == "case" &&
                int.Parse(row[1], CultureInfo.InvariantCulture) == caseId));
            var expected = fixture.Where(row => row[0] == "curve" &&
                int.Parse(row[1], CultureInfo.InvariantCulture) == caseId)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();

            Assert.Equal(expected.Length, int.Parse(caseRow[2], CultureInfo.InvariantCulture));
            Assert.Equal(expected.Length, actual.Count);
            for (var curveIndex = 0; curveIndex < actual.Count; curveIndex++)
            {
                Assert.Equal(curveIndex, int.Parse(expected[curveIndex][2], CultureInfo.InvariantCulture));
                var curve = actual[curveIndex];
                var actualCoordinates = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                    curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                for (var coordinate = 0; coordinate < actualCoordinates.Length; coordinate++)
                {
                    var expectedCoordinate = double.Parse(expected[curveIndex][coordinate + 3], CultureInfo.InvariantCulture);
                    Assert.InRange(Math.Abs(actualCoordinates[coordinate] - expectedCoordinate), 0d, 1e-8d);
                }
            }
        }
    }
}
