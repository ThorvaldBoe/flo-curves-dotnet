using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathStrokingZeroWidthUnderflowV080Tests
{
    [Fact]
    public void ZeroWidthOriginConstantMatchesPinnedRustOutput()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-stroke-zero-width-origin-0.8.0.csv"));
        var caseRow = fixture.Single(line => line.StartsWith("case,origin-constant,", StringComparison.Ordinal)).Split(',');
        Assert.Equal(1, int.Parse(caseRow[2], CultureInfo.InvariantCulture));

        var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
        [
            new PathSegment<Coord2>(new Coord2(0d, 0d), new Coord2(0d, 0d), new Coord2(0d, 0d))
        ]);
        var actual = PathStroking.StrokePath(path, 0d, new StrokeOptions());
        Assert.Single(actual);

        var pathRow = fixture.Single(line => line.StartsWith("path,origin-constant,", StringComparison.Ordinal)).Split(',');
        Assert.Equal(Number(pathRow[3]), actual[0].StartPoint.X);
        Assert.Equal(Number(pathRow[4]), actual[0].StartPoint.Y);
        var segmentRows = fixture.Where(line => line.StartsWith("segment,origin-constant,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(4, segmentRows.Length);
        Assert.Equal(segmentRows.Length, actual[0].Segments.Count);

        var start = actual[0].StartPoint;
        for (var index = 0; index < segmentRows.Length; index++)
        {
            var segment = actual[0].Segments[index];
            var expected = segmentRows[index].Skip(4).Select(Number).ToArray();
            var observed = new[] { start.X, start.Y, segment.Control1.X, segment.Control1.Y,
                segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
            Assert.Equal(8, expected.Length);
            for (var coordinate = 0; coordinate < expected.Length; coordinate++)
            {
                if (double.IsNaN(expected[coordinate]))
                    Assert.True(double.IsNaN(observed[coordinate]), $"segment={index}, coordinate={coordinate}");
                else
                    Assert.Equal(expected[coordinate], observed[coordinate]);
            }
            start = segment.EndPoint;
        }
    }

    [Fact]
    public void NonemptyPathWithNegativeWidthFailsFast()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
        [
            new PathSegment<Coord2>(new Coord2(0d, 10d), new Coord2(10d, 10d), new Coord2(10d, 0d))
        ]);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            PathStroking.StrokePath(path, -2d, new StrokeOptions()));

        Assert.Equal("width", exception.ParamName);
    }
    [Fact]
    public void ZeroWidthTinyArchMatchesPinnedRustOutputAfterDistanceUnderflow()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-stroke-zero-width-underflow-0.8.0.csv"));
        var cases = fixture.Where(line => line.StartsWith("case,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(5, cases.Length);

        foreach (var fields in cases)
        {
            var scale = Number(fields[1]);
            // The 1e-156 case refines about 15 million samples; it is checked in a bounded
            // child-process probe and kept out of the normal test suite's >1 GiB memory path.
            if (scale == 1e-156d) continue;

            Assert.Equal(1, int.Parse(fields[2], CultureInfo.InvariantCulture));
            var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
            [
                new PathSegment<Coord2>(new Coord2(0d, 10d * scale),
                    new Coord2(10d * scale, 10d * scale), new Coord2(10d * scale, 0d))
            ]);
            var actual = PathStroking.StrokePath(path, 0d, new StrokeOptions());
            Assert.Single(actual);

            var pathRow = fixture.Single(line => line.StartsWith($"path,{fields[1]},", StringComparison.Ordinal)).Split(',');
            Assert.Equal(Number(pathRow[3]), actual[0].StartPoint.X);
            Assert.Equal(Number(pathRow[4]), actual[0].StartPoint.Y);
            var segmentRows = fixture.Where(line => line.StartsWith($"segment,{fields[1]},", StringComparison.Ordinal))
                .Select(line => line.Split(',')).OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(int.Parse(fields[3], CultureInfo.InvariantCulture), segmentRows.Length);
            Assert.Equal(segmentRows.Length, actual[0].Segments.Count);

            var start = actual[0].StartPoint;
            for (var index = 0; index < segmentRows.Length; index++)
            {
                var segment = actual[0].Segments[index];
                var expected = segmentRows[index].Skip(4).Select(Number).ToArray();
                var observed = new[] { start.X, start.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(8, expected.Length);
                for (var coordinate = 0; coordinate < expected.Length; coordinate++)
                {
                    if (double.IsNaN(expected[coordinate]))
                        Assert.True(double.IsNaN(observed[coordinate]), $"scale={fields[1]}, segment={index}, coordinate={coordinate}");
                    else
                        Assert.Equal(expected[coordinate], observed[coordinate]);
                }
                start = segment.EndPoint;
            }
        }
    }

    private static double Number(string value) => value == "NaN"
        ? double.NaN
        : double.Parse(value, CultureInfo.InvariantCulture);
}
