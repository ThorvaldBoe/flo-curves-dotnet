using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveSearchV031Tests
{
    [Fact]
    public void SearchBoundsMatchesPinnedRustIntervalsAndOrdering()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "search-bounds-rust-0.3.1.csv");
        foreach (var line in File.ReadLines(fixturePath))
        {
            var fields = line.Split(',');
            Assert.True(fields.Length >= 4);
            Assert.Equal("case", fields[0]);
            var target = double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            var expectedCount = int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture);
            var expected = fields.Skip(4)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture))
                .ToArray();
            var actual = BezierAlgorithms.SearchBounds4(0.01d, 1d, -2d, 3d, 4d,
                (min, max) => min < target && max > target);

            Assert.Equal(expectedCount, expected.Length);
            Assert.Equal(expectedCount, actual.Count);
            for (var index = 0; index < expectedCount; index++)
                Assert.InRange(Math.Abs(actual[index] - expected[index]), 0d, 1e-15);
        }
    }

    [Fact]
    public void FindsTheParameterForAnXCoordinate()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, 1d, -2d, 3d, 4d, (min, max) => min < 1.5d && max > 1.5d);
        Assert.Single(values);
        Assert.InRange(Math.Abs(BezierAlgorithms.Basis(values[0], 1d, -2d, 3d, 4d) - 1.5d), 0d, 0.01d);
    }

    [Fact]
    public void CoordinatesOutsideTheCurveHaveNoMatches()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, 1d, -2d, 3d, 4d, (min, max) => min < 5d && max > 5d);
        Assert.Empty(values);
    }

    [Fact]
    public void SearchesGenericCoordinateBounds()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, new Coord2(1d, 0d), new Coord2(-2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d),
            (min, max) => min.X < 1.5d && max.X > 1.5d);
        Assert.Single(values);
    }

    [Fact]
    public void CurveSearchAndExtremityDefaultsMatchPinned031Results()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(1d, 0d),
            (new Coord2(-2d, 0d), new Coord2(3d, 0d)), new Coord2(4d, 0d));
        IBezierCurve<Curve<Coord2>, Coord2> sourceCurve = curve;

        var matches = sourceCurve.SearchWithBounds(0.01d, (min, max) => min.X < 0.5d && max.X > 0.5d);
        Assert.Equal([0.4052734375d, 0.06689453125d], matches);

        var extremities = sourceCurve.FindExtremities();
        Assert.Equal(2, extremities.Count);
        Assert.Equal(1d, extremities[0]);
        var sourceInteriorRoot = (-48d + Math.Sqrt(1008d)) / -72d;
        Assert.InRange(Math.Abs(extremities[1] - sourceInteriorRoot), 0d, 1e-15d);
    }
}
