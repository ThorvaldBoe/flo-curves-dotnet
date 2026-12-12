using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathStrokingZeroWidthSubnormalV080Tests
{
    [Fact]
    public void ZeroWidthArchAtLowerUnderflowScalesMatchesPinnedRust()
    {
        var fixture = OperatingSystem.IsLinux()
            ? "path-stroke-zero-width-subnormal-0.8.0-linux.csv"
            : "path-stroke-zero-width-subnormal-0.8.0.csv";
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Select(line => line.Split(',')).ToArray();
        var cases = rows.Where(row => row[0] == "case").ToArray();
        Assert.Equal(3, cases.Length);
        foreach (var caseRow in cases)
        {
            var caseIndex = int.Parse(caseRow[1], CultureInfo.InvariantCulture);
            var scale = Number(caseRow[2]);
            Assert.Equal(1, int.Parse(caseRow[3], CultureInfo.InvariantCulture));
            var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
            [
                new PathSegment<Coord2>(new Coord2(0d, 10d * scale),
                    new Coord2(10d * scale, 10d * scale), new Coord2(10d * scale, 0d))
            ]);
            var actual = Assert.Single(PathStroking.StrokePath(path, 0d, new StrokeOptions()));
            var pathRow = Assert.Single(rows.Where(row => row[0] == "path"
                && int.Parse(row[1], CultureInfo.InvariantCulture) == caseIndex));
            Assert.Equal(Number(pathRow[3]), actual.StartPoint.X);
            Assert.Equal(Number(pathRow[4]), actual.StartPoint.Y);
            var segments = rows.Where(row => row[0] == "segment"
                && int.Parse(row[1], CultureInfo.InvariantCulture) == caseIndex)
                .OrderBy(row => int.Parse(row[4], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(4, segments.Length);
            Assert.Equal(segments.Length, actual.Segments.Count);
            var start = actual.StartPoint;
            for (var index = 0; index < segments.Length; index++)
            {
                var segment = actual.Segments[index];
                var expected = segments[index].Skip(5).Select(Number).ToArray();
                var observed = new[] { start.X, start.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(8, expected.Length);
                for (var coordinate = 0; coordinate < expected.Length; coordinate++)
                {
                    if (double.IsNaN(expected[coordinate]))
                        Assert.True(double.IsNaN(observed[coordinate]), $"scale={scale:R}, segment={index}, coordinate={coordinate}");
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
