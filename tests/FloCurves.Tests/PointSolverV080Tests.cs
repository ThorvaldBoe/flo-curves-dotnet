using FloCurves.V0_8_0.Bezier;
using FloCurves.Internal;

namespace FloCurves.Tests;

public class PointSolverV080Tests
{
    [Fact]
    public void SolvesMonotonicAndNonMonotonicScalarFixtures()
    {
        Assert.InRange(Math.Abs(BezierAlgorithms.SolveBasisForT(0d, 0.33d, 0.66d, 1d, 0.5d)[0] - 0.5d), 0d, 0.01d);
        Assert.InRange(Math.Abs(BezierAlgorithms.SolveBasisForT(0d, 1d, 2d, 3d, 1.5d)[0] - 0.5d), 0d, 0.01d);
        var fixtures = new[] { (0d, 0.33d, 0.66d, 1d), (2d, 3d, 4d, 5d), (2d, -1d, 5d, 3d) };
        foreach (var (w1, w2, w3, w4) in fixtures)
        for (var index = 0; index <= 16; index++)
        {
            var point = w1 + index / 16d * (w4 - w1);
            foreach (var t in BezierAlgorithms.SolveBasisForT(w1, w2, w3, w4, point))
                Assert.InRange(Math.Abs(BezierAlgorithms.Basis(t, w1, w2, w3, w4) - point), 0d, 0.01d);
        }
    }

    [Fact]
    public void FindsParametersForCurvePointsAndRejectsDistantPoints()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(10d, 100d), (new Coord2(90d, 30d), new Coord2(40d, 140d)), new Coord2(220d, 220d));
        // Includes the full solve.rs::solve_t_for_many_positions grid plus solve_t_for_pos.
        foreach (var expected in new[] { 0d, 0.1d, 0.2d, 0.3d, 0.3333d, 0.4d, 0.5d, 0.6d, 0.7d, 0.8d, 0.9d, 1d })
        {
            var solved = curve.TForPoint(curve.PointAtPos(expected));
            Assert.NotNull(solved);
            Assert.InRange(Math.Abs(solved!.Value - expected), 0d, 0.001d);
        }
        Assert.Null(curve.TForPoint(new Coord2(45d, 23d)));

        var firstLine = Curve<Coord2>.FromPoints(new(1d, 5d), (new(5d / 3d, 13d / 3d), new(7d / 3d, 11d / 3d)), new(3d, 3d));
        var secondLine = Curve<Coord2>.FromPoints(new(5d, 1d), (new(13d / 3d, 5d / 3d), new(11d / 3d, 7d / 3d)), new(3d, 3d));
        Assert.InRange(Math.Abs(firstLine.TForPoint(new(3d, 3d))!.Value - 1d), 0d, 0.01d);
        Assert.InRange(Math.Abs(secondLine.TForPoint(new(3d, 3d))!.Value - 1d), 0d, 0.01d);
    }

    [Fact]
    public void GeneratedMonotoneCurvesMatchPinnedRustSolverOutputs()
    {
        var parameters = new[] { 0.01d, 0.05d, 0.1d, 0.2d, 0.3333d, 0.5d, 0.75d, 0.9d, 0.95d, 0.99d };
        var oracleRows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "point-solver-rust-0.8.0.csv"))
            .Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(1280, oracleRows.Length);
        var state = 0x5eed1234u;

        for (var fixture = 0; fixture < 128; fixture++)
        {
            var startX = fixture * 3d - 100d;
            var startY = NextUnit(ref state) * 200d - 100d;
            var span = 10d + NextUnit(ref state) * 100d;
            var control1X = 0.05d + NextUnit(ref state) * 0.35d;
            var control2X = 0.6d + NextUnit(ref state) * 0.35d;
            var control1Y = NextUnit(ref state) * 300d - 150d;
            var control2Y = NextUnit(ref state) * 300d - 150d;
            var endY = NextUnit(ref state) * 200d - 100d;
            var curve = Curve<Coord2>.FromPoints(
                new Coord2(startX, startY),
                (new Coord2(startX + span * control1X, control1Y),
                 new Coord2(startX + span * control2X, control2Y)),
                new Coord2(startX + span, endY));

            for (var sample = 0; sample < parameters.Length; sample++)
            {
                var expected = parameters[sample];
                var row = oracleRows[fixture * parameters.Length + sample];
                Assert.Equal(fixture, int.Parse(row[0], System.Globalization.CultureInfo.InvariantCulture));
                Assert.Equal(sample, int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture));
                Assert.Equal(expected, double.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture));
                var point = curve.PointAtPos(expected);
                var solved = curve.TForPoint(point);
                Assert.True(solved.HasValue, $"Fixture {fixture}, t={expected}: no parameter was found.");
                Assert.InRange(Math.Abs(solved!.Value - expected), 0d, 0.01d);
                var rustT = double.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(Math.Abs(solved.Value - rustT), 0d, 1e-10d);
            }
        }
    }

    private static double NextUnit(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state & 0x00ff_ffffu) / 16777216d;
    }

    [Fact]
    public void GenericSolverUsesCustomCurvePointEvaluation()
    {
        FloCurves.V0_8_0.Bezier.IBezierCurve<AlternateEvaluationCurve, Coord2> curve = new AlternateEvaluationCurve(
            new Coord2(-20d, 30d), (new Coord2(10d, -40d), new Coord2(50d, 90d)), new Coord2(80d, 10d));

        foreach (var expected in new[] { 0.01d, 0.1d, 0.3333d, 0.5d, 0.8d, 0.99d })
        {
            var solved = curve.TForPoint(curve.PointAtPos(expected));
            Assert.True(solved.HasValue, $"t={expected}: no parameter was found for the custom curve.");
            Assert.InRange(Math.Abs(solved!.Value - expected), 0d, 0.01d);
        }
    }

    [Fact]
    public void ScaleSensitiveCurvesMatchPinnedSolverBehavior()
    {
        (double Scale, double Offset, bool HasSolution)[] cases =
        [
            (1e-6d, 0d, true), (1e-3d, 1d, true), (1d, 1e6d, true),
            (1e6d, 1e9d, true), (1e12d, 1e15d, false)
        ];
        var parameters = new[] { 0.01d, 0.1d, 0.3333d, 0.5d, 0.9d, 0.99d };

        foreach (var (scale, offset, hasSolution) in cases)
        {
            var baseY = -offset * 0.37d;
            var curve = Curve<Coord2>.FromPoints(
                new Coord2(offset, baseY),
                (new Coord2(offset + scale * 0.2d, baseY + scale * 1.2d),
                 new Coord2(offset + scale * 0.8d, baseY - scale * 0.5d)),
                new Coord2(offset + scale, baseY + scale * 0.3d));

            foreach (var expected in parameters)
            {
                var solved = curve.TForPoint(curve.PointAtPos(expected));
                if (!hasSolution)
                {
                    // Both published Rust baselines return None for this extreme translated scale.
                    Assert.Null(solved);
                    continue;
                }
                Assert.True(solved.HasValue, $"Scale {scale:R}, offset {offset:R}, t={expected}: no parameter was found.");
                Assert.InRange(Math.Abs(solved!.Value - expected), 0d, 0.01d);
            }
        }
    }

    [Fact]
    public void ExtremeScaleAndOffsetMatrixMatchesPinnedRustSolverOutputs()
    {
        var parameters = new[] { 0.01d, 0.1d, 0.3333d, 0.5d, 0.9d, 0.99d };
        var fixture = OperatingSystem.IsWindows() ? "point-solver-scale-rust-0.8.0-windows.csv" : "point-solver-scale-rust-0.8.0.csv";
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(39 * parameters.Length, rows.Length);
        var mismatches = new List<string>();

        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            var caseIndex = index / parameters.Length;
            var sampleIndex = index % parameters.Length;
            Assert.Equal(caseIndex, int.Parse(row[0], System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(sampleIndex, int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture));
            var scale = double.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture);
            var offset = double.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture);
            var expected = parameters[sampleIndex];
            Assert.Equal(expected, double.Parse(row[4], System.Globalization.CultureInfo.InvariantCulture));

            var baseY = -offset * 0.37d;
            var curve = Curve<Coord2>.FromPoints(
                new Coord2(offset, baseY),
                (new Coord2(offset + scale * 0.2d, baseY + scale * 1.2d),
                 new Coord2(offset + scale * 0.8d, baseY - scale * 0.5d)),
                new Coord2(offset + scale, baseY + scale * 0.3d));
            var solved = curve.TForPoint(curve.PointAtPos(expected));

            if (row[5] == "none")
            {
                if (solved.HasValue) mismatches.Add($"case={caseIndex}, sample={sampleIndex}, scale={scale:R}, offset={offset:R}: Rust=None, C#={solved.Value:R}");
                Assert.Empty(row[6]);
            }
            else
            {
                Assert.Equal("some", row[5]);
                var rustT = double.Parse(row[6], System.Globalization.CultureInfo.InvariantCulture);
                if (!solved.HasValue) mismatches.Add($"case={caseIndex}, sample={sampleIndex}, scale={scale:R}, offset={offset:R}: Rust={rustT:R}, C#=None");
                else if (Math.Abs(solved.Value - rustT) > 1e-10d) mismatches.Add($"case={caseIndex}, sample={sampleIndex}, scale={scale:R}, offset={offset:R}: Rust={rustT:R}, C#={solved.Value:R}");
            }
        }
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches.Take(30)));
    }

    [Fact]
    public void SolvesForThePinnedNearStartRoundedFragmentPoint()
    {
        var fragment = Curve<Coord2>.FromPoints(new(503.12144515225805, 515.6925644864517),
            (new(521.5881487814031, 608.5309529306364), new(540.0548524105482, 701.369341374821)),
            new(558.5270966048384, 794.2355841209692));
        var remaining = Curve<Coord2>.FromPoints(new(522.6328735351563, 613.7830200195313),
            (new(544.3945922851563, 609.47509765625), new(565.159912109375, 598.8888549804688)),
            new(582.0244140625, 582.0244140625));

        Assert.Equal(CurveCategory.Linear, BezierAlgorithms.CharacterizeCurve(fragment));
        var parameter = fragment.TForPoint(remaining.StartPoint);
        Assert.NotNull(parameter);
        Assert.True(fragment.PointAtPos(parameter!.Value).DistanceTo(remaining.StartPoint) < 0.02d);
    }

    [Fact]
    public void OnlyAddsEndpointsForExactCoordinateMatches()
    {
        var roots = BezierAlgorithms.SolveBasisForT(0d, 0d, 0d, 1d, -1e-10d);
        Assert.DoesNotContain(0d, roots);
        Assert.Contains(0d, BezierAlgorithms.SolveBasisForT(0d, 0d, 0d, 1d, 0d));
    }

    [Fact]
    public void ExactEndpointUsesPublishedReleaseToleranceForNearbyInteriorRoot()
    {
        const double epsilon = 0.0000005d;
        var roots = BezierAlgorithms.SolveBasisForT(
            0d, -epsilon / 3d, (1d - 2d * epsilon) / 3d, 1d - epsilon, 0d);

        // The 0.8.0 release filters roots at or below TINY_T after restoring an exact endpoint.
        Assert.Equal(new[] { 0d }, roots);
    }

    [Fact]
    public void RepeatedAndNearRepeatedScalarRootsMatchRoots008()
    {
        var doubleRoot = BezierAlgorithms.SolveBasisForT(0.25d, -1d / 12d, -1d / 12d, 0.25d, 0d);
        var tripleRoot = BezierAlgorithms.SolveBasisForT(-0.125d, 0.125d, -0.125d, 0.125d, 0d);
        var endpointRoot = BezierAlgorithms.SolveBasisForT(0d, 0d, 1d / 3d, 1d, 0d);
        var noRealRoots = BezierAlgorithms.SolveBasisForT(0.25d, -1d / 12d, -1d / 12d, 0.25d, -1e-8d);
        var twoNearRoots = BezierAlgorithms.SolveBasisForT(0.25d, -1d / 12d, -1d / 12d, 0.25d, 1e-8d);

        Assert.Equal(new[] { 0.5d }, doubleRoot);
        Assert.Equal(new[] { 0.5d }, tripleRoot);
        Assert.Equal(new[] { 0d }, endpointRoot);
        Assert.Empty(noRealRoots);
        Assert.Equal(2, twoNearRoots.Count);
        Assert.InRange(Math.Abs(twoNearRoots[0] - 0.4999d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(twoNearRoots[1] - 0.5001d), 0d, 1e-12d);
    }

    [Fact]
    public void QuadraticBackendMatchesRoots008NumericalStabilityFixtures()
    {
        Assert.Empty(RealPolynomialRoots.SolveQuadratic(1d, 0d, 1d));
        Assert.Equal(new[] { 0d }, RealPolynomialRoots.SolveQuadratic(0d, 0d, 0d));
        Assert.Equal(new[] { -1d, 1d }, RealPolynomialRoots.SolveQuadratic(1d, 0d, -1d));

        AssertRootsNear([-1e-30d, 1e20d], RealPolynomialRoots.SolveQuadratic(1e-20d, -1d, -1e-30d));
        AssertRootsNear([-1e-15d, 1e15d], RealPolynomialRoots.SolveQuadratic(1d, -1e15d, -1d));
    }

    [Fact]
    public void QuadraticBackendMatchesPublishedRoots008ArchiveFixtures()
    {
        var cases = new (double A, double B, double C, double[] Roots)[]
        {
            (1e-20d, -1d, -1e-30d, [-1e-30d, 1e20d]),
            (-1e-20d, 1d, 1e-30d, [-1e-30d, 1e20d]),
            (1e-20d, -1d, 1d, [1d, 1e20d]),
            (-1e-20d, 1d, 1d, [-1d, 1e20d]),
            (-1e-20d, 1d, -1d, [1d, 1e20d]),
            (1d, -1e15d, -1d, [-1e-15d, 1e15d]),
            (-1d, 1e15d, 1d, [-1e-15d, 1e15d])
        };

        foreach (var (a, b, c, expected) in cases)
            AssertRootsNear(expected, RealPolynomialRoots.SolveQuadratic(a, b, c));
    }

    [Fact]
    public void PublishedRootsArchivesShareTheNearRepeatedQuadraticBehavior()
    {
        var epsilon52 = Math.ScaleB(1d, -52);
        var epsilon53 = Math.ScaleB(1d, -53);
        var legacyRoots = RealPolynomialRoots.SolveQuadratic006(1d, 1d + epsilon52, 0.25d + epsilon53);
        var currentRoots = RealPolynomialRoots.SolveQuadratic(1d, 1d + epsilon52, 0.25d + epsilon53);

        Assert.Equal(new[] { -0.5000000000000001d }, legacyRoots);
        Assert.Equal(legacyRoots, currentRoots);
    }

    [Fact]
    public void CubicBackendMatchesRoots008RepeatedAndSmallDiscriminantFixtures()
    {
        Assert.Equal(new[] { 0d }, RealPolynomialRoots.SolveCubic(1d, 0d, 0d, 0d));
        Assert.Equal(new[] { -1d, 0d, 1d }, RealPolynomialRoots.SolveCubic(1d, 0d, -1d, 0d));

        var smallLeadingCoefficient = RealPolynomialRoots.SolveCubic(
            -0.000000000000000040410628481035d,
            0.0126298310280606d,
            -0.100896606408756d,
            0.0689539597036461d);
        AssertRootsNear([0.7583841816097057d, 7.233267996296344d, 312537357195212.9d],
            smallLeadingCoefficient, 1e-8d);
    }

    private static void AssertRootsNear(IReadOnlyList<double> expected, IReadOnlyList<double> actual,
        double relativeTolerance = 1e-14d)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var index = 0; index < expected.Count; index++)
            Assert.InRange(Math.Abs(actual[index] / expected[index] - 1d), 0d, relativeTolerance);
    }

    private static void AssertRootsMatchSource(IReadOnlyList<double> expected, IReadOnlyList<double> actual, string context)
    {
        Assert.True(expected.Count == actual.Count,
            $"{context}: expected {expected.Count} roots [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
        for (var index = 0; index < expected.Count; index++)
        {
            if (double.IsInfinity(expected[index]))
            {
                Assert.Equal(expected[index], actual[index]);
                continue;
            }

            var tolerance = 1e-11d * Math.Max(Math.Abs(expected[index]), 1d);
            Assert.InRange(Math.Abs(actual[index] - expected[index]), 0d, tolerance);
        }
    }

    [Fact]
    public void StaticAxisSolverMatchesTheCurveAccuracyApi()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(2d, 5d), new Coord2(7d, -2d)), new Coord2(10d, 3d));
        const double expected = 0.37d;
        var point = curve.PointAtPos(expected);

        var solved = BezierAlgorithms.SolveCurveForTAlongAxis(curve, point, 1e-8d);

        Assert.NotNull(solved);
        Assert.InRange(Math.Abs(solved!.Value - expected), 0d, 1e-6d);
        Assert.Null(BezierAlgorithms.SolveCurveForTAlongAxis(curve, new Coord2(100d, -100d), 1e-8d));
    }

    [Theory]
    [InlineData(1d, 5d)]
    [InlineData(5d, 1d)]
    public void StaticAxisSolverFindsLineEndpointAtTOne(double startX, double startY)
    {
        var curve = new FloCurves.V0_8_0.Line.Line<Coord2>(new(startX, startY), new(3d, 3d)).ToBezierCurve();

        var solved = BezierAlgorithms.SolveCurveForTAlongAxis(curve, new Coord2(3d, 3d), 0.01d);

        Assert.NotNull(solved);
        Assert.True(Math.Abs(solved!.Value - 1d) < 0.01d);
    }

    private sealed class AlternateEvaluationCurve : FloCurves.V0_8_0.Bezier.IBezierCurve<AlternateEvaluationCurve, Coord2>
    {
        public AlternateEvaluationCurve(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

        public Coord2 StartPoint { get; }
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; }
        public Coord2 EndPoint { get; }

        public AlternateEvaluationCurve Clone() => new(StartPoint, ControlPoints, EndPoint);

        public Coord2 PointAtPos(double t)
            => BezierAlgorithms.DeCasteljau4(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
    }
}
