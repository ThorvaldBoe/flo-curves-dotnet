using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class ArbitraryDegreeBezierV080Tests
{
    [Fact]
    public void PolynomialControlPolygonFindsItsFiveRoots()
    {
        var controlPoints = BezierAlgorithms.PolynomialToBezier<Coord2>([-0.0012d, 0.0274d, -0.225d, 0.85d, -1.5d, 1d]);
        var roots = BezierAlgorithms.FindBezierRoots(controlPoints);

        Assert.Equal(5, roots.Count);
        var expected = new[] { 0.1d, 0.2d, 0.3d, 0.4d, 0.5d };
        for (var index = 0; index < expected.Length; index++)
            Assert.Equal(expected[index], roots[index], precision: 3);

        foreach (var t in expected)
        {
            var point = BezierAlgorithms.DeCasteljauN(t, controlPoints);
            Assert.True(Math.Abs(point.Y) < 0.1d,
                $"Polynomial conversion residual at t={t:R} was {point.Y:R}.");
        }
    }

    [Theory]
    [InlineData(1d)]
    [InlineData(-1d)]
    public void RootFinderTerminatesAtAnExactTripleCrossingAfterSubdivisionStopsMakingProgress(double direction)
    {
        var controlPoints = new[]
        {
            new Coord2(0d, direction), new Coord2(1d / 3d, -direction),
            new Coord2(2d / 3d, direction), new Coord2(1d, -direction)
        };

        Assert.Equal([direction, -direction, direction, -direction], controlPoints.Select(point => point.Y));
        var roots = BezierAlgorithms.FindBezierRoots(controlPoints);

        Assert.Equal([0.5d], roots);
        Assert.Equal(0d, BezierAlgorithms.DeCasteljauN(roots[0], controlPoints).Y, precision: 14);
    }

    [Fact]
    public void ArbitraryDegreeEvaluationAgreesAcrossSubdivision()
    {
        var points = BezierAlgorithms.PolynomialToBezier<Coord2>([1d, -2d, 3d, 4d, -1d]);
        var split = 0.37d;
        var (left, right) = BezierAlgorithms.SubdivideN(split, points);

        Assert.Equal(points[0], BezierAlgorithms.DeCasteljauN(0d, points));
        Assert.Equal(points[^1], BezierAlgorithms.DeCasteljauN(1d, points));
        for (var index = 0; index <= 20; index++)
        {
            var t = index / 20d;
            Assert.True(BezierAlgorithms.DeCasteljauN(t, left).DistanceTo(BezierAlgorithms.DeCasteljauN(t * split, points)) < 1e-10d);
            Assert.True(BezierAlgorithms.DeCasteljauN(t, right).DistanceTo(BezierAlgorithms.DeCasteljauN(split + t * (1d - split), points)) < 1e-10d);
        }
    }

    [Fact]
    public void ArbitraryDegreeEvaluationMatchesPinnedRust080Oracle()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "de-casteljau-n-0.8.0.csv");
        foreach (var row in File.ReadAllLines(fixturePath).Skip(1))
        {
            var fields = row.Split(',');
            var testCase = int.Parse(fields[0], System.Globalization.CultureInfo.InvariantCulture);
            var count = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var t = Parse(fields[2]);
            var expected = new Coord2(Parse(fields[3]), Parse(fields[4]));
            var points = Enumerable.Range(0, count).Select(index =>
            {
                var i = (double)index;
                var ySign = index % 2 == 0 ? 1d : -1d;
                return new Coord2(0.75d * (i * i - 2d * i + 1.5d), ySign * 0.5d * (i + 1d) + 0.13d * i);
            }).ToArray();
            var actual = BezierAlgorithms.DeCasteljauN(t, points);

            Assert.True(expected.DistanceTo(actual) <= 1e-12d,
                $"case {testCase}, count {count}, t {t:R}: expected {expected}, actual {actual}");
        }
    }

    [Fact]
    public void PolynomialConversionMatchesPowerBasisAcrossUnitInterval()
    {
        var coefficients = new[] { -0.0012d, 0.0274d, -0.225d, 0.85d, -1.5d, 1d };
        var points = BezierAlgorithms.PolynomialToBezier<Coord2>(coefficients);

        for (var index = 0; index <= 100; index++)
        {
            var t = index / 100d;
            var expected = 0d;
            for (var coefficientIndex = coefficients.Length - 1; coefficientIndex >= 0; coefficientIndex--)
                expected = expected * t + coefficients[coefficientIndex];

            var actual = BezierAlgorithms.DeCasteljauN(t, points);
            Assert.Equal(t, actual.X, precision: 12);
            Assert.Equal(expected, actual.Y, precision: 11);
        }
    }

    [Fact]
    public void ArbitraryDegreeDerivativeMatchesDifferentiatedPolynomial()
    {
        var coefficients = new[] { 1d, -2d, 3d, 4d, -1d };
        var points = BezierAlgorithms.PolynomialToBezier<Coord2>(coefficients);
        var derivative = BezierAlgorithms.DerivativeN(points);

        Assert.Equal(points.Length - 1, derivative.Count);
        for (var index = 0; index <= 40; index++)
        {
            var t = index / 40d;
            var expected = 0d;
            for (var coefficientIndex = coefficients.Length - 1; coefficientIndex >= 1; coefficientIndex--)
                expected = expected * t + coefficientIndex * coefficients[coefficientIndex];

            Assert.Equal(expected, BezierAlgorithms.DeCasteljauN(t, derivative).Y, precision: 11);
        }
    }

    [Fact]
    public void NewtonRaphsonFindsTheLinearBezierIntercept()
    {
        var points = BezierAlgorithms.PolynomialToBezier<Coord2>([-0.2d, 1d]);
        var intercept = BezierAlgorithms.FindXInterceptNewtonRaphson(points.Select(point => point.Y).ToArray(), 0.9d);

        Assert.Equal(0.2d, intercept, precision: 12);
    }

    [Fact]
    public void RootFinderPreservesPinnedCrossingOnlyBehaviorAtTangenciesAndEndpoints()
    {
        var endpointZero = BezierAlgorithms.PolynomialToBezier<Coord2>([0d, 1d]);
        var tangentZero = BezierAlgorithms.PolynomialToBezier<Coord2>([0.25d, -1d, 1d]);

        Assert.Empty(BezierAlgorithms.FindBezierRoots(endpointZero));
        Assert.Empty(BezierAlgorithms.FindBezierRoots(tangentZero));
    }

    [Fact]
    public void RootFinderPreservesAsymmetricEndpointCrossingRules()
    {
        var omittedAtStart = BezierAlgorithms.FindBezierRoots(BezierAlgorithms.PolynomialToBezier<Coord2>([0d, 1d]));
        var reportedAtStart = BezierAlgorithms.FindBezierRoots(BezierAlgorithms.PolynomialToBezier<Coord2>([0d, -1d]));
        var reportedAtEnd = BezierAlgorithms.FindBezierRoots(BezierAlgorithms.PolynomialToBezier<Coord2>([-1d, 1d]));
        var omittedAtEnd = BezierAlgorithms.FindBezierRoots(BezierAlgorithms.PolynomialToBezier<Coord2>([1d, -1d]));

        Assert.Empty(omittedAtStart);
        Assert.Equal([0d], reportedAtStart);
        Assert.Equal([1d], reportedAtEnd);
        Assert.Empty(omittedAtEnd);
    }

    [Fact]
    public void PolynomialRootSetsMatchPinnedFloCurves080OracleAcrossDegreesAndNumericalCases()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "bezier-roots-0.8.0-rust.csv");
        var rows = File.ReadAllLines(fixturePath).Skip(1);

        foreach (var row in rows)
        {
            var columns = row.Split(',');
            var coefficients = columns[1].Split(';').Select(Parse).ToArray();
            var expected = string.IsNullOrEmpty(columns[2])
                ? Array.Empty<double>()
                : columns[2].Split(';').Select(Parse).ToArray();
            var controlPoints = BezierAlgorithms.PolynomialToBezier<Coord2>(coefficients);
            var actual = BezierAlgorithms.FindBezierRoots(controlPoints);

            Assert.True(actual.Count == expected.Length,
                $"{columns[0]}: expected {expected.Length} roots [{string.Join(", ", expected)}], got {actual.Count} [{string.Join(", ", actual)}].");
            for (var index = 0; index < expected.Length; index++)
                Assert.True(Math.Abs(actual[index] - expected[index]) <= 1e-6d,
                    $"{columns[0]} root {index}: expected {expected[index]:R}, got {actual[index]:R}.");
        }
    }

    private static double Parse(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
