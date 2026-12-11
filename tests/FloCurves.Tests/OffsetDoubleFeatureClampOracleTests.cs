using System.Globalization;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetDoubleFeatureClampOracleTests
{
    [Fact]
    public void V031LmsOffsetMatchesPinnedTagAcrossNearCutoffDoubleFeatures()
    {
        var rows = ReadRows("offset-double-feature-clamp-0.3.1-rust.csv");
        var features = rows.Where(row => row[0] == "feature").ToDictionary(row => row[1], StringComparer.Ordinal);
        var cases = rows.Where(row => row[0] == "case").ToDictionary(row => row[1], StringComparer.Ordinal);
        var curves = rows.Where(row => row[0] == "curve").GroupBy(row => row[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray(), StringComparer.Ordinal);
        Assert.Equal(2, features.Count);
        Assert.Equal(2, cases.Count);
        Assert.Equal(2, curves.Count);

        foreach (var name in new[] { "near_below", "near_above" })
        {
            var source = Create031(name, out var end);
            var feature = V031.BezierAlgorithms.FeaturesForCurve(source, 0.01d);
            Assert.Equal("DoubleInflectionPoint", feature.Kind.ToString());
            AssertNear(Parse(features[name][2]), feature.FirstT, 1e-12d, $"{name} first feature");
            AssertNear(Parse(features[name][3]), feature.SecondT, 1e-12d, $"{name} second feature");
            Assert.True(name == "near_below" ? feature.SecondT < 0.0001d : feature.SecondT > 0.0001d);
            Assert.Equal(end.X, Parse(cases[name][3]));
            Assert.Equal(end.Y, Parse(cases[name][4]));

            var actual = V031.CurveOffset.Offset(source, 0.25d, 1.5d);
            Assert.Equal(int.Parse(cases[name][2], CultureInfo.InvariantCulture), actual.Count);
            AssertMatches(curves[name], actual.Select(Points).ToArray(), name, 2);
        }
    }

    [Fact]
    public void V080LmsAndScalingOffsetsMatchPublishedArchiveAcrossNearCutoffDoubleFeatures()
    {
        var rows = ReadRows("offset-double-feature-clamp-0.8.0-rust.csv");
        var features = rows.Where(row => row[0] == "feature").ToDictionary(row => row[1], StringComparer.Ordinal);
        var cases = rows.Where(row => row[0] == "case").ToDictionary(row => $"{row[1]}|{row[2]}", StringComparer.Ordinal);
        var curves = rows.Where(row => row[0] == "curve").GroupBy(row => $"{row[1]}|{row[2]}", StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray(), StringComparer.Ordinal);
        Assert.Equal(2, features.Count);
        Assert.Equal(4, cases.Count);
        Assert.Equal(4, curves.Count);

        foreach (var name in new[] { "near_below", "near_above" })
        {
            var source = Create080(name, out var end);
            var feature = V080.BezierAlgorithms.FeaturesForCurve(source, 0.01d);
            Assert.Equal("DoubleInflectionPoint", feature.Kind.ToString());
            AssertNear(Parse(features[name][2]), feature.FirstT, 1e-12d, $"{name} first feature");
            AssertNear(Parse(features[name][3]), feature.SecondT, 1e-12d, $"{name} second feature");
            Assert.True(name == "near_below" ? feature.SecondT < 0.0001d : feature.SecondT > 0.0001d);

            foreach (var api in new[] { "offset", "scaling" })
            {
                var key = $"{name}|{api}";
                var row = cases[key];
                Assert.Equal(end.X, Parse(row[4]));
                Assert.Equal(end.Y, Parse(row[5]));
                var actual = api == "offset"
                    ? V080.CurveOffset.Offset(source, 0.25d, 1.5d)
                    : V080.CurveOffset.OffsetScaling(source, 0.25d, 1.5d);
                Assert.Equal(int.Parse(row[3], CultureInfo.InvariantCulture), actual.Count);
                AssertMatches(curves[key], actual.Select(Points).ToArray(), $"{name}/{api}", 3);
            }
        }
    }

    private static V031.Curve<Coord2> Create031(string name, out Coord2 end)
    {
        end = End(name);
        return V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(0d, 1d), new Coord2(1d, 1d)), end);
    }

    private static V080.Curve<Coord2> Create080(string name, out Coord2 end)
    {
        end = End(name);
        return V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(0d, 1d), new Coord2(1d, 1d)), end);
    }

    private static Coord2 End(string name)
    {
        var t = name == "near_below" ? 0.000099d : 0.000101d;
        const double other = 0.5d;
        var a = -1d / (t * other);
        var b = -a * (t + other);
        return new(3d - b, a + b);
    }

    private static string[][] ReadRows(string filename)
        => File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", filename))
            .Select(line => line.Split(',')).ToArray();

    private static double[] Points(V031.Curve<Coord2> curve)
        => [curve.StartPoint.X, curve.StartPoint.Y, curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
            curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y, curve.EndPoint.X, curve.EndPoint.Y];

    private static double[] Points(V080.Curve<Coord2> curve)
        => [curve.StartPoint.X, curve.StartPoint.Y, curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
            curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y, curve.EndPoint.X, curve.EndPoint.Y];

    private static void AssertMatches(string[][] expected, double[][] actual, string name, int segmentIndexColumn)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var index = 0; index < actual.Length; index++)
        {
            Assert.Equal(index, int.Parse(expected[index][segmentIndexColumn], CultureInfo.InvariantCulture));
            for (var coordinate = 0; coordinate < 8; coordinate++)
                AssertNear(Parse(expected[index][segmentIndexColumn + 1 + coordinate]), actual[index][coordinate], 1e-6d,
                    $"{name}, segment {index}, coordinate {coordinate}");
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, double tolerance, string field)
        => Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"{field}: Rust={expected:R}, C#={actual:R}, tolerance={tolerance:R}.");
    [Fact]
    public void V031LmsOffsetMatchesPinnedTagAcrossNearUpperCutoffDoubleFeatures()
    {
        var rows = ReadRows("offset-double-feature-upper-0.3.1-rust.csv");
        var features = rows.Where(row => row[0] == "feature").ToDictionary(row => row[1], StringComparer.Ordinal);
        var cases = rows.Where(row => row[0] == "case").ToDictionary(row => row[1], StringComparer.Ordinal);
        var curves = rows.Where(row => row[0] == "curve").GroupBy(row => row[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray(), StringComparer.Ordinal);

        foreach (var (name, t) in new[] { ("upper_below", 0.999899d), ("upper_above", 0.999901d) })
        {
            var end = End(t);
            var source = V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(0d, 1d), new Coord2(1d, 1d)), end);
            var feature = V031.BezierAlgorithms.FeaturesForCurve(source, 0.01d);
            Assert.Equal("DoubleInflectionPoint", feature.Kind.ToString());
            AssertNear(Parse(features[name][2]), feature.FirstT, 1e-12d, $"{name} first feature");
            AssertNear(Parse(features[name][3]), feature.SecondT, 1e-12d, $"{name} second feature");
            Assert.True(name == "upper_below" ? feature.FirstT < 0.9999d : feature.FirstT > 0.9999d);
            Assert.Equal(end.X, Parse(cases[name][3]));
            Assert.Equal(end.Y, Parse(cases[name][4]));
            var actual = V031.CurveOffset.Offset(source, 0.25d, 1.5d);
            Assert.Equal(int.Parse(cases[name][2], CultureInfo.InvariantCulture), actual.Count);
            AssertMatches(curves[name], actual.Select(Points).ToArray(), name, 2);
        }
    }

    [Fact]
    public void V080LmsAndScalingOffsetsMatchPublishedArchiveAcrossNearUpperCutoffDoubleFeatures()
    {
        var rows = ReadRows("offset-double-feature-upper-0.8.0-rust.csv");
        var features = rows.Where(row => row[0] == "feature").ToDictionary(row => row[1], StringComparer.Ordinal);
        var cases = rows.Where(row => row[0] == "case").ToDictionary(row => $"{row[1]}|{row[2]}", StringComparer.Ordinal);
        var curves = rows.Where(row => row[0] == "curve").GroupBy(row => $"{row[1]}|{row[2]}", StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray(), StringComparer.Ordinal);

        foreach (var (name, t) in new[] { ("upper_below", 0.999899d), ("upper_above", 0.999901d) })
        {
            var end = End(t);
            var source = V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new Coord2(0d, 1d), new Coord2(1d, 1d)), end);
            var feature = V080.BezierAlgorithms.FeaturesForCurve(source, 0.01d);
            Assert.Equal("DoubleInflectionPoint", feature.Kind.ToString());
            AssertNear(Parse(features[name][2]), feature.FirstT, 1e-12d, $"{name} first feature");
            AssertNear(Parse(features[name][3]), feature.SecondT, 1e-12d, $"{name} second feature");
            Assert.True(name == "upper_below" ? feature.FirstT < 0.9999d : feature.FirstT > 0.9999d);

            foreach (var api in new[] { "offset", "scaling" })
            {
                var key = $"{name}|{api}";
                var row = cases[key];
                Assert.Equal(end.X, Parse(row[4]));
                Assert.Equal(end.Y, Parse(row[5]));
                var actual = api == "offset"
                    ? V080.CurveOffset.Offset(source, 0.25d, 1.5d)
                    : V080.CurveOffset.OffsetScaling(source, 0.25d, 1.5d);
                Assert.Equal(int.Parse(row[3], CultureInfo.InvariantCulture), actual.Count);
                AssertMatches(curves[key], actual.Select(Points).ToArray(), $"{name}/{api}", 3);
            }
        }
    }

    private static Coord2 End(double t)
    {
        const double other = 0.5d;
        var a = -1d / (t * other);
        var b = -a * (t + other);
        return new(3d - b, a + b);
    }
}
