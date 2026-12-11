using System.Globalization;
using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Offset031 = FloCurves.V0_3_1.Bezier.CurveOffset;
using Offset080 = FloCurves.V0_8_0.Bezier.CurveOffset;
using Line080 = FloCurves.V0_8_0.Line.LineOperations;

namespace FloCurves.Tests;

public class OffsetUncoveredBranchesRustOracleTests
{
    [Fact]
    public void V031ParallelEndpointNormalLinesMatchPinnedRustFallback()
    {
        var curve = Curve031.FromPoints(new(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, 10d)), new(10d, 0d));
        var actual = Offset031.Offset(curve, 2d, 5d);

        _ = Assert.Single(actual);
        AssertMatches("offset-parallel-endpoint-normals-0.3.1-rust.csv",
            actual.Select(item => (item.StartPoint, item.ControlPoints.Control1,
                item.ControlPoints.Control2, item.EndPoint)).ToArray());
    }

    [Fact]
    public void V080ScalingSubdividesNonlinearCurveWhenEndpointRaysDoNotMeet()
    {
        var curve = Curve080.FromPoints(new(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, 10d)), new(10d, 0d));
        Assert.False(Line080.TryRayIntersection(curve.StartPoint, curve.StartPoint + new Coord2(-1d, 0d),
            curve.EndPoint, curve.EndPoint + new Coord2(1d, 0d), out _));

        var actual = Offset080.OffsetScaling(curve, 2d, 5d);

        Assert.Equal(10, actual.Count);
        AssertMatches("offset-parallel-endpoint-rays-0.8.0-rust.csv",
            actual.Select(item => (item.StartPoint, item.ControlPoints.Control1,
                item.ControlPoints.Control2, item.EndPoint)).ToArray());
    }

    [Fact]
    public void V031ChordBoundarySafetySubdivisionMatchesPinnedRust()
    {
        var curve = Curve031.FromPoints(new(0d, 0d),
            (new Coord2(4d, 0d), new Coord2(9d, -1d)), new(10d, 0d));
        var actual = Offset031.Offset(curve, 0.25d, 1.5d);

        Assert.Equal(2, actual.Count);
        AssertMatches("offset-chord-boundary-safety-0.3.1-rust.csv",
            actual.Select(item => (item.StartPoint, item.ControlPoints.Control1,
                item.ControlPoints.Control2, item.EndPoint)).ToArray());
    }

    [Fact]
    public void V080ScalingExtremitySubdivisionMatchesPinnedRust()
    {
        var curve = Curve080.FromPoints(new(0d, 0d),
            (new Coord2(4d, 0d), new Coord2(9d, -1d)), new(10d, 0d));
        Assert.InRange(Math.Abs(curve.TangentAtPos(2d / 3d).Y), 0d, 1e-12d);
        var endNormal = new Coord2(-Math.Sqrt(0.5d), Math.Sqrt(0.5d));
        Assert.True(Line080.TryRayIntersection(curve.StartPoint, new Coord2(0d, 1d),
            curve.EndPoint, curve.EndPoint + endNormal, out var intersection));
        Assert.InRange(intersection.DistanceTo(new Coord2(0d, 10d)), 0d, 1e-9d);

        var actual = Offset080.OffsetScaling(curve, 0.25d, 1.5d);

        Assert.Equal(6, actual.Count);
        AssertMatches("offset-scaling-extremity-0.8.0-rust.csv",
            actual.Select(item => (item.StartPoint, item.ControlPoints.Control1,
                item.ControlPoints.Control2, item.EndPoint)).ToArray());
    }

    [Fact]
    public void V080ScalingMatchesPinnedRustAcrossMidpointAndMaximumDepthRecursion()
    {
        var curve = Curve080.FromPoints(new(0d, 0d),
            (new Coord2(-169.41907814268790844d, -198.53312184407135987d),
             new Coord2(3.88343758016458196d, 147.38198318077684235d)), new(100d, 0d));
        var actual = Offset080.OffsetScaling(curve, 0.25d, 1.5d);

        Assert.Equal(21, actual.Count);
        AssertMatches("offset-scaling-max-depth-0.8.0-rust.csv",
            actual.Select(item => (item.StartPoint, item.ControlPoints.Control1,
                item.ControlPoints.Control2, item.EndPoint)).ToArray());
    }

    [Fact]
    public void V080ScalingMatchesPinnedRustAcrossFocalRatioCutoff()
    {
        foreach (var (name, endTangentX, expectedCount, ratioAboveCutoff) in new[]
        {
            ("above", 0.005d, 1, true),
            ("below", 0.0051d, 10, false)
        })
        {
            var curve = Curve080.FromPoints(new(0d, 0d),
                (new Coord2(3d, 0d), new Coord2(10d - endTangentX, 9d)), new(10d, 10d));
            Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(curve));
            var interiorExtremities = curve.FindExtremities().Where(t => t > 0.01d && t < 0.99d).ToArray();
            Assert.Empty(interiorExtremities);

            var startNormal = curve.NormalAtPos(0d).ToUnitVector();
            var endNormal = curve.NormalAtPos(1d).ToUnitVector();
            Assert.True(Line080.TryRayIntersection(curve.StartPoint, curve.StartPoint + startNormal,
                curve.EndPoint, curve.EndPoint + endNormal, out var intersection));
            var startDistance = intersection.DistanceTo(curve.StartPoint);
            var endDistance = intersection.DistanceTo(curve.EndPoint);
            var ratio = Math.Min(startDistance, endDistance) / Math.Max(startDistance, endDistance);
            Assert.Equal(ratioAboveCutoff, ratio >= 0.995d);

            var actual = Offset080.OffsetScaling(curve, 0.25d, 1.5d);
            Assert.Equal(expectedCount, actual.Count);
            AssertMatchesCase("offset-scaling-ratio-threshold-0.8.0-rust.csv", name,
                actual.Select(item => (item.StartPoint, item.ControlPoints.Control1,
                    item.ControlPoints.Control2, item.EndPoint)).ToArray());
        }
    }

    [Fact]
    public void V080ScalingUsesDirectOutputAtExactFocalRatioCutoff()
    {
        const double endY = 38.999999999999595d;
        var curve = Curve080.FromPoints(new(0d, 0d),
            (new Coord2(3d, 0d), new Coord2(119d, endY - 0.75d)), new(120d, endY));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(curve));
        Assert.Empty(curve.FindExtremities().Where(t => t > 0.01d && t < 0.99d).ToArray());

        var startNormal = curve.NormalAtPos(0d).ToUnitVector();
        var endNormal = curve.NormalAtPos(1d).ToUnitVector();
        Assert.True(Line080.TryRayIntersection(curve.StartPoint, curve.StartPoint + startNormal,
            curve.EndPoint, curve.EndPoint + endNormal, out var intersection));
        var startDistance = intersection.DistanceTo(curve.StartPoint);
        var endDistance = intersection.DistanceTo(curve.EndPoint);
        var ratio = Math.Min(startDistance, endDistance) / Math.Max(startDistance, endDistance);
        Assert.Equal(0.995d, ratio);

        var actual = Offset080.OffsetScaling(curve, 0.25d, 1.5d);
        Assert.Single(actual);
        AssertMatchesCase("offset-scaling-ratio-threshold-0.8.0-rust.csv", "equal",
            actual.Select(item => (item.StartPoint, item.ControlPoints.Control1,
                item.ControlPoints.Control2, item.EndPoint)).ToArray());
    }

    private static void AssertMatchesCase(string fixtureName, string caseName,
        IReadOnlyList<(Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> actual)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        var rows = File.ReadLines(path).Skip(1).Select(line => line.Split(','))
            .Where(fields => fields[0] == caseName).ToArray();
        Assert.Equal(actual.Count, rows.Length);
        for (var index = 0; index < actual.Count; index++)
        {
            Assert.Equal(index, int.Parse(rows[index][1], CultureInfo.InvariantCulture));
            var points = new[] { actual[index].Start, actual[index].Control1,
                actual[index].Control2, actual[index].End };
            for (var point = 0; point < points.Length; point++)
            {
                var offset = 2 + point * 2;
                var expectedX = double.Parse(rows[index][offset], CultureInfo.InvariantCulture);
                var expectedY = double.Parse(rows[index][offset + 1], CultureInfo.InvariantCulture);
                var label = fixtureName + "/" + caseName + ", segment " + index + ", point " + point;
                Assert.True(Math.Abs(expectedX - points[point].X) <= 1e-8d,
                    label + " x: Rust=" + expectedX.ToString("R", CultureInfo.InvariantCulture)
                    + ", C#=" + points[point].X.ToString("R", CultureInfo.InvariantCulture));
                Assert.True(Math.Abs(expectedY - points[point].Y) <= 1e-8d,
                    label + " y: Rust=" + expectedY.ToString("R", CultureInfo.InvariantCulture)
                    + ", C#=" + points[point].Y.ToString("R", CultureInfo.InvariantCulture));
            }
        }
    }

    private static void AssertMatches(string fixtureName,
        IReadOnlyList<(Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> actual)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        var rows = File.ReadLines(path).Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(actual.Count, rows.Length);

        for (var index = 0; index < actual.Count; index++)
        {
            Assert.Equal(index, int.Parse(rows[index][0], CultureInfo.InvariantCulture));
            var points = new[] { actual[index].Start, actual[index].Control1,
                actual[index].Control2, actual[index].End };
            for (var point = 0; point < points.Length; point++)
            {
                var offset = 1 + point * 2;
                var expectedX = double.Parse(rows[index][offset], CultureInfo.InvariantCulture);
                var expectedY = double.Parse(rows[index][offset + 1], CultureInfo.InvariantCulture);
                Assert.True(Math.Abs(expectedX - points[point].X) <= 1e-8d,
                    $"{fixtureName}, segment {index}, point {point} x: Rust={expectedX:R}, C#={points[point].X:R}");
                Assert.True(Math.Abs(expectedY - points[point].Y) <= 1e-8d,
                    $"{fixtureName}, segment {index}, point {point} y: Rust={expectedY:R}, C#={points[point].Y:R}");
            }
        }
    }
}
