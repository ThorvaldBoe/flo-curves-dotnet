using System.Globalization;
using FloCurves;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fit031 = FloCurves.V0_3_1.Bezier.CurveFitting;
using Fit080 = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFittingRandomRustOracleTests
{
    [Fact]
    public void V031RandomizedDifficultCurvesMatchPinnedRustOutputs()
        => AssertMatches("curve-fit-random-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V080RandomizedDifficultCurvesMatchPinnedRustOutputs()
        => AssertMatches("curve-fit-random-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V031ReversedRandomizedDifficultCurvesMatchPinnedRustOutputs()
        => AssertMatches("curve-fit-random-reversed-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-random-reversed-inputs.csv");

    [Fact]
    public void V080ReversedRandomizedDifficultCurvesMatchPinnedRustOutputs()
        => AssertMatches("curve-fit-random-reversed-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-random-reversed-inputs.csv");
    [Fact]
    public void V031AdversarialScaleAndTranslationCurvesMatchPinnedRustOutputs()
        => AssertAdversarialMatches("curve-fit-adversarial-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V080AdversarialScaleAndTranslationCurvesMatchPinnedRustOutputs()
        => AssertAdversarialMatches("curve-fit-adversarial-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V031ReversedAdversarialScaleAndTranslationCurvesMatchPinnedRustOutputs()
        => AssertAdversarialMatches("curve-fit-adversarial-reversed-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-adversarial-reversed-inputs.csv");

    [Fact]
    public void V080ReversedAdversarialScaleAndTranslationCurvesMatchPinnedRustOutputs()
        => AssertAdversarialMatches("curve-fit-adversarial-reversed-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-adversarial-reversed-inputs.csv");
    [Fact]
    public void V031DenseTwoFrequencyProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-two-frequency-profile-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V080DenseTwoFrequencyProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-two-frequency-profile-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V031QuadraticallyClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-nonuniform-profile-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-nonuniform-profile-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V080QuadraticallyClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-nonuniform-profile-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-nonuniform-profile-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V031SymmetricallyEndpointClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-endpoint-clustered-profile-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-endpoint-clustered-profile-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V080SymmetricallyEndpointClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-endpoint-clustered-profile-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-endpoint-clustered-profile-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V031InteriorClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-interior-clustered-profile-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-interior-clustered-profile-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V080InteriorClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-interior-clustered-profile-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-interior-clustered-profile-inputs.csv", expectedSampleCount: 257);

    [WindowsLinuxFact]
    public void V031IncreasingFrequencyChirpProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-frequency-chirp-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-frequency-chirp-inputs.csv", expectedSampleCount: 257);

    [WindowsLinuxFact]
    public void V080IncreasingFrequencyChirpProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-frequency-chirp-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-frequency-chirp-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V031ReversedIncreasingFrequencyChirpProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-frequency-chirp-reversed-0.3.1", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-frequency-chirp-reversed-inputs.csv", expectedSampleCount: 257,
            useHostSpecificOutputFixture: true);

    [Fact]
    public void V080ReversedIncreasingFrequencyChirpProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-frequency-chirp-reversed-0.8.0", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-frequency-chirp-reversed-inputs.csv", expectedSampleCount: 257,
            useHostSpecificOutputFixture: true);
    [Fact]
    public void V031LocalizedInflectionDensityProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-local-inflection-density-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-local-inflection-density-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V080LocalizedInflectionDensityProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-local-inflection-density-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-local-inflection-density-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V031NearCuspClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-near-cusp-profile-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-near-cusp-profile-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V080NearCuspClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-near-cusp-profile-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-near-cusp-profile-inputs.csv", expectedSampleCount: 257);

    [WindowsLinuxFact]
    public void V031ReversedNearCuspClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-near-cusp-reversed-profile-0.3.1", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-near-cusp-reversed-profile-inputs.csv", expectedSampleCount: 257, useHostSpecificOutputFixture: true);

    [WindowsLinuxFact]
    public void V080ReversedNearCuspClusteredProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-near-cusp-reversed-profile-0.8.0", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-near-cusp-reversed-profile-inputs.csv", expectedSampleCount: 257, useHostSpecificOutputFixture: true);

    [WindowsLinuxFact]
    public void V031OffSampleCuspProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-off-sample-cusp-profile-0.3.1", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-off-sample-cusp-profile-inputs.csv", expectedSampleCount: 256, useHostSpecificOutputFixture: true);

    [WindowsLinuxFact]
    public void V080OffSampleCuspProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-off-sample-cusp-profile-0.8.0", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-off-sample-cusp-profile-inputs.csv", expectedSampleCount: 256, useHostSpecificOutputFixture: true);

    [Fact]
    public void V031DualFeatureMixedDensityProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-dual-feature-mixed-density-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-dual-feature-mixed-density-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V080DualFeatureMixedDensityProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-dual-feature-mixed-density-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-dual-feature-mixed-density-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V031ReversedDualFeatureMixedDensityProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-dual-feature-reversed-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-dual-feature-reversed-inputs.csv", expectedSampleCount: 257);

    [Fact]
    public void V080ReversedDualFeatureMixedDensityProfileMatchesPinnedRustOutput()
        => AssertAdditionalProfileMatches("curve-fit-dual-feature-reversed-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-dual-feature-reversed-inputs.csv", expectedSampleCount: 257);
    [WindowsLinuxFact]
    public void V080ClosedLoopSeamRotationsMatchPinnedRustOutputs()
    {
        var fixtureName = OperatingSystem.IsLinux()
            ? "curve-fit-loop-seam-rotations-0.8.0-linux.csv"
            : "curve-fit-loop-seam-rotations-0.8.0.csv";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            fixtureName);
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var rotationRows = rows.Where(row => row[0] == "rotation").ToArray();
        var expectedRotations = Enumerable.Range(0, 256).ToArray();
        Assert.Equal(expectedRotations, rotationRows.Select(row => int.Parse(row[1], CultureInfo.InvariantCulture)));

        foreach (var rotationRow in rotationRows)
        {
            var rotation = int.Parse(rotationRow[1], CultureInfo.InvariantCulture);
            var inputRows = rows.Where(row => row[0] == "input" && int.Parse(row[1], CultureInfo.InvariantCulture) == rotation)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(257, inputRows.Length);
            Assert.All(inputRows.Select((row, index) => (row, index)), item =>
                Assert.Equal(item.index, int.Parse(item.row[2], CultureInfo.InvariantCulture)));
            var samples = inputRows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            Assert.Equal(samples[0], samples[^1]);
            Assert.NotEqual(samples[0], samples[1]);

            var countRow = Assert.Single(rows.Where(row => row[0] == "fit_counts"
                && int.Parse(row[1], CultureInfo.InvariantCulture) == rotation));
            var expectedRows = rows.Where(row => row[0] == "curve"
                && int.Parse(row[1], CultureInfo.InvariantCulture) == rotation)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            var expectedCount = int.Parse(countRow[2], CultureInfo.InvariantCulture);
            Assert.Equal(expectedCount, expectedRows.Length);
            var fitted = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(
                Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
            Assert.Equal(expectedRows.Length, fitted.Count);

            for (var index = 0; index < fitted.Count; index++)
            {
                var row = expectedRows[index];
                Assert.Equal(index, int.Parse(row[2], CultureInfo.InvariantCulture));
                var curve = fitted[index];
                AssertPoint(ParsePoint(row, 3), curve.StartPoint, rotation, index, "start");
                AssertPoint(ParsePoint(row, 5), curve.ControlPoints.Control1, rotation, index, "control1");
                AssertPoint(ParsePoint(row, 7), curve.ControlPoints.Control2, rotation, index, "control2");
                AssertPoint(ParsePoint(row, 9), curve.EndPoint, rotation, index, "end");
            }
        }
    }
    [Fact]
    public void V080ClosedEndpointClusteredLoopMatchesPinnedRustOutput()
    {
        var fixtureName = OperatingSystem.IsLinux()
            ? "curve-fit-closed-endpoint-clustered-loop-0.8.0-linux.csv"
            : "curve-fit-closed-endpoint-clustered-loop-0.8.0.csv";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            fixtureName);
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var inputRows = rows.Where(row => row[0] == "input").ToArray();
        var outputRows = rows.Where(row => row[0] == "curve").ToArray();
        var fitCountRow = Assert.Single(rows.Where(row => row[0] == "fit_counts"));
        Assert.Equal(257, inputRows.Length);
        Assert.Equal(int.Parse(fitCountRow[1], CultureInfo.InvariantCulture), outputRows.Length);
        Assert.All(inputRows.Select((row, index) => (row, index)), item =>
            Assert.Equal(item.index, int.Parse(item.row[1], CultureInfo.InvariantCulture)));

        var samples = inputRows.Select(row => new Coord2(Parse(row[2]), Parse(row[3]))).ToArray();
        Assert.Equal(samples[0], samples[^1]);
        var fitted = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(
            Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
        Assert.Equal(outputRows.Length, fitted.Count);
        for (var index = 0; index < fitted.Count; index++)
        {
            var row = outputRows[index];
            Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
            var curve = fitted[index];
            AssertPoint(ParsePoint(row, 2), curve.StartPoint, 0, index, "start");
            AssertPoint(ParsePoint(row, 4), curve.ControlPoints.Control1, 0, index, "control1");
            AssertPoint(ParsePoint(row, 6), curve.ControlPoints.Control2, 0, index, "control2");
            AssertPoint(ParsePoint(row, 8), curve.EndPoint, 0, index, "end");
        }
    }

    [Fact]
    public void V080ClosedClockwiseLoopMatchesPinnedRustOutput()
    {
        var fixtureName = OperatingSystem.IsLinux()
            ? "curve-fit-closed-clockwise-loop-0.8.0-linux.csv"
            : "curve-fit-closed-clockwise-loop-0.8.0.csv";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            fixtureName);
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var inputRows = rows.Where(row => row[0] == "input").ToArray();
        var outputRows = rows.Where(row => row[0] == "curve").ToArray();
        var fitCountRow = Assert.Single(rows.Where(row => row[0] == "fit_counts"));
        Assert.Equal(257, inputRows.Length);
        Assert.Equal(int.Parse(fitCountRow[1], CultureInfo.InvariantCulture), outputRows.Length);
        Assert.All(inputRows.Select((row, index) => (row, index)), item =>
            Assert.Equal(item.index, int.Parse(item.row[1], CultureInfo.InvariantCulture)));

        var samples = inputRows.Select(row => new Coord2(Parse(row[2]), Parse(row[3]))).ToArray();
        Assert.Equal(samples[0], samples[^1]);
        Assert.NotEqual(samples[0], samples[1]);
        var signedAreaTwice = Enumerable.Range(0, samples.Length - 1)
            .Sum(index => samples[index].X * samples[index + 1].Y - samples[index + 1].X * samples[index].Y);
        Assert.True(signedAreaTwice < 0d, $"Expected clockwise sample order, signed double-area={signedAreaTwice:R}");

        var fitted = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(
            Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
        Assert.Equal(outputRows.Length, fitted.Count);
        for (var index = 0; index < fitted.Count; index++)
        {
            var row = outputRows[index];
            Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
            var curve = fitted[index];
            AssertPoint(ParsePoint(row, 2), curve.StartPoint, 0, index, "start");
            AssertPoint(ParsePoint(row, 4), curve.ControlPoints.Control1, 0, index, "control1");
            AssertPoint(ParsePoint(row, 6), curve.ControlPoints.Control2, 0, index, "control2");
            AssertPoint(ParsePoint(row, 8), curve.EndPoint, 0, index, "end");
        }
    }

    [Fact]
    public void V080ClosedLoopRepeatedSeamSampleMatchesPinnedRustOutput()
    {
        var fixtureName = OperatingSystem.IsLinux()
            ? "curve-fit-closed-repeated-seam-loop-0.8.0-linux.csv"
            : "curve-fit-closed-repeated-seam-loop-0.8.0.csv";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            fixtureName);
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var inputRows = rows.Where(row => row[0] == "input").ToArray();
        var outputRows = rows.Where(row => row[0] == "curve").ToArray();
        var fitCountRow = Assert.Single(rows.Where(row => row[0] == "fit_counts"));
        Assert.Equal(258, inputRows.Length);
        Assert.Equal(int.Parse(fitCountRow[1], CultureInfo.InvariantCulture), outputRows.Length);
        Assert.All(inputRows.Select((row, index) => (row, index)), item =>
            Assert.Equal(item.index, int.Parse(item.row[1], CultureInfo.InvariantCulture)));

        var samples = inputRows.Select(row => new Coord2(Parse(row[2]), Parse(row[3]))).ToArray();
        Assert.Equal(samples[0], samples[1]);
        Assert.Equal(samples[0], samples[^1]);
        var fitted = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(
            Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
        Assert.Equal(outputRows.Length, fitted.Count);
        for (var index = 0; index < fitted.Count; index++)
        {
            var row = outputRows[index];
            Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
            var curve = fitted[index];
            AssertPoint(ParsePoint(row, 2), curve.StartPoint, 1, index, "start");
            AssertPoint(ParsePoint(row, 4), curve.ControlPoints.Control1, 1, index, "control1");
            AssertPoint(ParsePoint(row, 6), curve.ControlPoints.Control2, 1, index, "control2");
            AssertPoint(ParsePoint(row, 8), curve.EndPoint, 1, index, "end");
        }
    }
    [WindowsLinuxFact]
    public void V031ThresholdBoundaryProfileMatchesPinnedRustOutput()
        => AssertThresholdProfileMatches("curve-fit-threshold-boundary-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [WindowsLinuxFact]
    public void V080ThresholdBoundaryProfileMatchesPinnedRustOutput()
        => AssertThresholdProfileMatches("curve-fit-threshold-boundary-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V031SampleCountsAroundHundredPointBlockBoundariesMatchPinnedRust()
        => AssertMatches("curve-fit-block-boundary-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-block-boundary-inputs.csv", expectedCaseCount: 6);

    [Fact]
    public void V080SampleCountsAroundHundredPointBlockBoundariesMatchPinnedRust()
        => AssertMatches("curve-fit-block-boundary-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint),
            inputFixture: "curve-fit-block-boundary-inputs.csv", expectedCaseCount: 6);

    private static void AssertThresholdProfileMatches<TCurve>(string outputFixture,
        Func<IReadOnlyList<Coord2>, double, IReadOnlyList<TCurve>?> fit,
        Func<TCurve, (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> points)
    {
        var inputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-fit-threshold-boundary-inputs.csv");
        var inputs = File.ReadLines(inputPath).Skip(1).Select(line => line.Split(','))
            .GroupBy(row => int.Parse(row[0], CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key)
            .ToArray();
        Assert.Equal(8, inputs.Length);

        var outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", outputFixture);
        var outputRows = File.ReadLines(outputPath).Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.NotEmpty(outputRows);

        foreach (var inputCase in inputs)
        {
            var caseId = inputCase.Key;
            var rows = inputCase.OrderBy(row => int.Parse(row[1], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(9, rows.Length);
            Assert.All(rows.Select((row, index) => (row, index)), item =>
                Assert.Equal(item.index, int.Parse(item.row[1], CultureInfo.InvariantCulture)));
            var maxError = Parse(rows[0][2]);
            Assert.All(rows, row => Assert.Equal(maxError, Parse(row[2])));
            var samples = rows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            var actual = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(samples, maxError));
            var expected = outputRows.Where(row => int.Parse(row[0], CultureInfo.InvariantCulture) == caseId).ToArray();
            Assert.NotEmpty(expected);
            Assert.True(expected.Length == actual.Count,
                $"case={caseId}, maxError={maxError:R}, Rust segments={expected.Length}, C# segments={actual.Count}");

            for (var index = 0; index < actual.Count; index++)
            {
                var row = expected[index];
                Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
                var curve = points(actual[index]);
                AssertPoint(ParsePoint(row, 2), curve.Start, caseId, index, "start");
                AssertPoint(ParsePoint(row, 4), curve.Control1, caseId, index, "control1");
                AssertPoint(ParsePoint(row, 6), curve.Control2, caseId, index, "control2");
                AssertPoint(ParsePoint(row, 8), curve.End, caseId, index, "end");
            }
        }
    }

    private static void AssertMatches<TCurve>(string outputFixture,
        Func<IReadOnlyList<Coord2>, double, IReadOnlyList<TCurve>?> fit,
        Func<TCurve, (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> points,
        string inputFixture = "curve-fit-random-inputs.csv", int expectedCaseCount = 48)
    {
        var inputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture);
        var inputs = File.ReadLines(inputPath).Skip(1).Select(line => line.Split(','))
            .GroupBy(row => int.Parse(row[0], CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key)
            .ToArray();
        Assert.Equal(expectedCaseCount, inputs.Length);

        var outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", outputFixture);
        var outputRows = File.ReadLines(outputPath).Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.NotEmpty(outputRows);

        foreach (var inputCase in inputs)
        {
            var caseId = inputCase.Key;
            var rows = inputCase.OrderBy(row => int.Parse(row[1], CultureInfo.InvariantCulture)).ToArray();
            var maxError = Parse(rows[0][2]);
            var samples = rows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            var actual = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(samples, maxError));
            var expected = outputRows.Where(row => int.Parse(row[0], CultureInfo.InvariantCulture) == caseId).ToArray();
            Assert.NotEmpty(expected);
            Assert.True(expected.Length == actual.Count, $"case={caseId}, Rust segments={expected.Length}, C# segments={actual.Count}");

            for (var index = 0; index < actual.Count; index++)
            {
                var row = expected[index];
                Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
                var curve = points(actual[index]);
                AssertPoint(ParsePoint(row, 2), curve.Start, caseId, index, "start");
                AssertPoint(ParsePoint(row, 4), curve.Control1, caseId, index, "control1");
                AssertPoint(ParsePoint(row, 6), curve.Control2, caseId, index, "control2");
                AssertPoint(ParsePoint(row, 8), curve.End, caseId, index, "end");
            }
        }
    }

    private static void AssertAdversarialMatches<TCurve>(string outputFixture,
        Func<IReadOnlyList<Coord2>, double, IReadOnlyList<TCurve>?> fit,
        Func<TCurve, (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> points,
        string inputFixture = "curve-fit-adversarial-inputs.csv")
    {
        var inputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture);
        var inputs = File.ReadLines(inputPath).Skip(1).Select(line => line.Split(','))
            .GroupBy(row => int.Parse(row[0], CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key)
            .ToArray();
        Assert.Equal(60, inputs.Length);

        var outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", outputFixture);
        var outputRows = File.ReadLines(outputPath).Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.NotEmpty(outputRows);

        foreach (var inputCase in inputs)
        {
            var caseId = inputCase.Key;
            var rows = inputCase.OrderBy(row => int.Parse(row[1], CultureInfo.InvariantCulture)).ToArray();
            var maxError = Parse(rows[0][2]);
            var samples = rows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            var scale = Math.Max(samples.Max(point => point.X) - samples.Min(point => point.X),
                samples.Max(point => point.Y) - samples.Min(point => point.Y));
            var actual = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(samples, maxError));
            var expected = outputRows.Where(row => int.Parse(row[0], CultureInfo.InvariantCulture) == caseId).ToArray();
            Assert.NotEmpty(expected);
            Assert.True(expected.Length == actual.Count, $"case={caseId}, Rust segments={expected.Length}, C# segments={actual.Count}");

            for (var index = 0; index < actual.Count; index++)
            {
                var row = expected[index];
                Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
                var curve = points(actual[index]);
                AssertAdversarialPoint(ParsePoint(row, 2), curve.Start, scale, caseId, index, "start");
                AssertAdversarialPoint(ParsePoint(row, 4), curve.Control1, scale, caseId, index, "control1");
                AssertAdversarialPoint(ParsePoint(row, 6), curve.Control2, scale, caseId, index, "control2");
                AssertAdversarialPoint(ParsePoint(row, 8), curve.End, scale, caseId, index, "end");
            }
        }
    }

    private static void AssertAdditionalProfileMatches<TCurve>(string outputFixture,
        Func<IReadOnlyList<Coord2>, double, IReadOnlyList<TCurve>?> fit,
        Func<TCurve, (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> points,
        string inputFixture = "curve-fit-two-frequency-profile-inputs.csv", int expectedSampleCount = 257,
        bool useHostSpecificOutputFixture = false)
    {
        var inputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture);
        var rows = File.ReadLines(inputPath).Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(expectedSampleCount, rows.Length);
        Assert.All(rows.Select((row, index) => (row, index)), item =>
        {
            Assert.Equal(0, int.Parse(item.row[0], CultureInfo.InvariantCulture));
            Assert.Equal(item.index, int.Parse(item.row[1], CultureInfo.InvariantCulture));
        });

        var maxError = Parse(rows[0][2]);
        Assert.All(rows, row => Assert.Equal(maxError, Parse(row[2])));
        var samples = rows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
        var actual = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(samples, maxError));

        if (useHostSpecificOutputFixture)
        {
            var host = OperatingSystem.IsWindows() ? "windows" : "linux";
            var hostFixture = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{outputFixture}-{host}.csv");
            if (File.Exists(hostFixture)) outputFixture = System.IO.Path.GetFileNameWithoutExtension(hostFixture);
        }

        var outputFileName = useHostSpecificOutputFixture ? $"{outputFixture}.csv" : outputFixture;
        var outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", outputFileName);
        var expected = File.ReadLines(outputPath).Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.NotEmpty(expected);
        Assert.Equal(expected.Length, actual.Count);
        for (var index = 0; index < actual.Count; index++)
        {
            var row = expected[index];
            Assert.Equal(0, int.Parse(row[0], CultureInfo.InvariantCulture));
            Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
            var curve = points(actual[index]);
            AssertPoint(ParsePoint(row, 2), curve.Start, 0, index, "start");
            AssertPoint(ParsePoint(row, 4), curve.Control1, 0, index, "control1");
            AssertPoint(ParsePoint(row, 6), curve.Control2, 0, index, "control2");
            AssertPoint(ParsePoint(row, 8), curve.End, 0, index, "end");
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static Coord2 ParsePoint(string[] row, int offset)
        => new(Parse(row[offset]), Parse(row[offset + 1]));

    private static void AssertPoint(Coord2 expected, Coord2 actual, int caseId, int curveIndex, string component)
    {
        if (!double.IsFinite(expected.X) || !double.IsFinite(expected.Y)
            || !double.IsFinite(actual.X) || !double.IsFinite(actual.Y))
        {
            Assert.Equal(expected.X, actual.X);
            Assert.Equal(expected.Y, actual.Y);
            return;
        }

        var tolerance = 5e-9d * Math.Max(1d, Math.Max(Math.Abs(expected.X), Math.Abs(expected.Y)));
        Assert.True(expected.DistanceTo(actual) <= tolerance,
            $"case={caseId}, curve={curveIndex}, {component}: Rust={expected}, C#={actual}, tolerance={tolerance:R}");
    }

    private static void AssertAdversarialPoint(Coord2 expected, Coord2 actual, double scale,
        int caseId, int curveIndex, string component)
    {
        if (!double.IsFinite(expected.X) || !double.IsFinite(expected.Y)
            || !double.IsFinite(actual.X) || !double.IsFinite(actual.Y))
        {
            Assert.Equal(expected.X, actual.X);
            Assert.Equal(expected.Y, actual.Y);
            return;
        }

        var ulpX = Math.BitIncrement(Math.Abs(expected.X)) - Math.Abs(expected.X);
        var ulpY = Math.BitIncrement(Math.Abs(expected.Y)) - Math.Abs(expected.Y);
        var tolerance = Math.Max(8d * Math.Max(ulpX, ulpY), 5e-9d * scale);
        Assert.True(expected.DistanceTo(actual) <= tolerance,
            $"case={caseId}, curve={curveIndex}, {component}: Rust={expected}, C#={actual}, tolerance={tolerance:R}");
    }
}
