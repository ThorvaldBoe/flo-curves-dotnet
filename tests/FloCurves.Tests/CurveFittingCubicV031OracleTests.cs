using System.Globalization;
using FloCurves;
using Fitting = FloCurves.V0_3_1.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFittingCubicV031OracleTests
{
    [Theory]
    [MemberData(nameof(Cases))]
    public void FitCurveCubicMatchesPinnedRustOutputs(int caseId, Coord2[] samples,
        Coord2 startTangent, Coord2 endTangent, double maxError)
    {
        var actual = Fitting.FitCurveCubic<Coord2>(samples, startTangent, endTangent, maxError);
        var fixture = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "fit-cubic-0.3.1-rust.csv"))
            .Select(line => line.Split(',')).ToArray();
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

    public static IEnumerable<object[]> Cases()
    {
        yield return new object[]
        {
            0,
            new[] { new Coord2(2d, 3d), new Coord2(8d, 9d) },
            new Coord2(0d, 1d), new Coord2(1d, 0d), 0.1d
        };
        yield return new object[]
        {
            1,
            new[] { new Coord2(1d, 2d), new Coord2(2d, 8d), new Coord2(4d, 10d), new Coord2(7d, 7d), new Coord2(10d, 3d) },
            new Coord2(0.15d, 0.99d), new Coord2(0.85d, -0.52d), 0.25d
        };
        yield return new object[]
        {
            2,
            new[] { new Coord2(0d, 0d), new Coord2(2d, 6d), new Coord2(4d, 0d), new Coord2(6d, 6d), new Coord2(8d, 0d), new Coord2(10d, 6d), new Coord2(12d, 0d) },
            new Coord2(0.2d, 0.98d), new Coord2(0.2d, -0.98d), 0.01d
        };
        yield return new object[] { 3, Zigzag(), new Coord2(0d, 0d), new Coord2(0d, 0d), 0.01d };
        yield return new object[] { 4, Zigzag(), new Coord2(0d, 0d), new Coord2(0.2d, -0.98d), 0.01d };
        yield return new object[] { 5, Zigzag(), new Coord2(0.2d, 0.98d), new Coord2(0d, 0d), 0.01d };
        yield return new object[] { 6, Zigzag(), new Coord2(0.002d, 0.0098d), new Coord2(0.002d, -0.0098d), 0.01d };
        yield return new object[] { 7, Zigzag(), new Coord2(2d, 9.8d), new Coord2(2d, -9.8d), 0.01d };
        yield return new object[] { 8, Zigzag(), new Coord2(-0.2d, -0.98d), new Coord2(-0.2d, 0.98d), 0.01d };
        yield return new object[] { 9, Zigzag(), new Coord2(1d, 0d), new Coord2(-1d, 0d), 0.01d };
        yield return new object[] { 10, Zigzag(), new Coord2(0d, 1d), new Coord2(0d, -1d), 0.01d };
        yield return new object[] { 11, Zigzag(), new Coord2(0.2d, 0.98d), new Coord2(0.2d, -0.98d), 0d };
        yield return new object[] { 12, Zigzag(), new Coord2(0.2d, 0.98d), new Coord2(0.2d, -0.98d), 0.001d };
        yield return new object[] { 13, Zigzag(), new Coord2(0.2d, 0.98d), new Coord2(0.2d, -0.98d), 0.1d };
        yield return new object[] { 14, Zigzag(), new Coord2(0.2d, 0.98d), new Coord2(0.2d, -0.98d), double.PositiveInfinity };
        yield return new object[] { 15, Zigzag(), new Coord2(0.2d, 0.98d), new Coord2(0.2d, -0.98d), double.NaN };
        yield return new object[] { 16, Zigzag(), new Coord2(0.2d, 0.98d), new Coord2(0.2d, -0.98d), double.Epsilon };
    }

    private static Coord2[] Zigzag() => [
        new(0d, 0d), new(2d, 6d), new(4d, 0d), new(6d, 6d), new(8d, 0d), new(10d, 6d), new(12d, 0d)
    ];
}
