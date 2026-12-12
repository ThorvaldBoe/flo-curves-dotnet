using FloCurves.Internal;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class PointSolverV031Tests
{
    [Fact]
    public void SolvesMonotonicAndNonMonotonicScalarFixtures()
    {
        Assert.InRange(Math.Abs(BezierAlgorithms.SolveBasisForT(0d, 0.33d, 0.66d, 1d, 0.5d)[0] - 0.5d), 0d, 0.01d);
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
        var oracleRows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "point-solver-rust-0.3.1.csv"))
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
        FloCurves.V0_3_1.Bezier.IBezierCurve<AlternateEvaluationCurve, Coord2> curve = new AlternateEvaluationCurve(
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
        var fixture = OperatingSystem.IsWindows() ? "point-solver-scale-rust-0.3.1-windows.csv" : "point-solver-scale-rust-0.3.1.csv";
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
    public void ClampsTinyOutOfRangeRootsToThePinnedEndpoint()
    {
        var roots = BezierAlgorithms.SolveBasisForT(0d, 0d, 0d, 1d, -1e-37d);
        Assert.Contains(0d, roots);
        Assert.DoesNotContain(roots, root => root < 0d);
    }

    [Fact]
    public void RepeatedAndNearRepeatedScalarRootsMatchRoots006()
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
    public void LegacyQuadraticBackendMatchesRoots006SmallAndLargeCoefficientFixtures()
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
        {
            var actual = RealPolynomialRoots.SolveQuadratic006(a, b, c);
            Assert.Equal(expected.Length, actual.Count);
            for (var index = 0; index < expected.Length; index++)
                Assert.InRange(Math.Abs(actual[index] / expected[index] - 1d), 0d, 1e-14d);
        }
    }

    [Fact]
    public void GenericSolverMatchesThePinnedFixedToleranceApi()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(2d, 5d), new Coord2(7d, -2d)), new Coord2(10d, 3d));
        const double expected = 0.37d;
        var point = curve.PointAtPos(expected);

        var solved = BezierAlgorithms.SolveCurveForT(curve, point);

        Assert.NotNull(solved);
        Assert.InRange(Math.Abs(solved!.Value - expected), 0d, 1e-6d);
        Assert.Null(BezierAlgorithms.SolveCurveForT(curve, new Coord2(100d, -100d)));
    }

    [Theory]
    [InlineData(1d, 5d)]
    [InlineData(5d, 1d)]
    public void GenericSolverFindsLineEndpointAtTOne(double startX, double startY)
    {
        var curve = new FloCurves.V0_3_1.Line.Line<Coord2>(new(startX, startY), new(3d, 3d)).ToBezierCurve();

        var solved = BezierAlgorithms.SolveCurveForT(curve, new Coord2(3d, 3d));

        Assert.NotNull(solved);
        Assert.True(Math.Abs(solved!.Value - 1d) < 0.01d);
    }

    private sealed class AlternateEvaluationCurve : FloCurves.V0_3_1.Bezier.IBezierCurve<AlternateEvaluationCurve, Coord2>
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
