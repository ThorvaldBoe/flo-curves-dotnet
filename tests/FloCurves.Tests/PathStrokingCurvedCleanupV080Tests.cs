using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public sealed class PathStrokingCurvedCleanupV080Tests
{
    [Theory]
    [InlineData(LineJoin.Bevel, "bevel")]
    [InlineData(LineJoin.Round, "round")]
    [InlineData(LineJoin.Miter, "miter")]
    public void CurvedFigureEightCleanupMatchesPinnedRustGeometry(LineJoin join, string joinName)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .CurveTo((new Coord2(-1d, 6d), new Coord2(-8d, 6d)), new Coord2(-8d, 0d))
            .CurveTo((new Coord2(-8d, -6d), new Coord2(-1d, -6d)), new Coord2(0d, 0d))
            .CurveTo((new Coord2(1d, -6d), new Coord2(8d, -6d)), new Coord2(8d, 0d))
            .CurveTo((new Coord2(8d, 6d), new Coord2(1d, 6d)), new Coord2(0d, 0d)).Build();
        var options = new StrokeOptions().WithAccuracy(0.002d).WithMinSampleDistance(0.001d)
            .WithJoin(join).WithRemoveInteriorPoints();
        var paths = PathStroking.StrokePath(source, 2d, options);

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-stroke-curved-figure-eight-0.8.0-windows.csv"));
        var rows = fixture.Skip(1).Select(line => line.Split(',')).Where(fields => fields[0] == joinName).ToArray();
        Assert.NotEmpty(rows);
        var groups = rows.GroupBy(fields => int.Parse(fields[1], CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key).ToArray();
        Assert.Equal(groups.Length, paths.Count);
        static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

        for (var pathIndex = 0; pathIndex < groups.Length; pathIndex++)
        {
            var group = groups[pathIndex];
            var segmentRows = group.OrderBy(fields => int.Parse(fields[5], CultureInfo.InvariantCulture)).ToArray();
            var actualPath = paths[pathIndex];
            Assert.Equal(int.Parse(group.First()[2], CultureInfo.InvariantCulture), actualPath.Segments.Count);
            Assert.InRange(actualPath.StartPoint.DistanceTo(new Coord2(Number(group.First()[3]), Number(group.First()[4]))), 0d, 1e-6d);
            Assert.Equal(actualPath.Segments.Count, segmentRows.Length);

            var currentStart = actualPath.StartPoint;
            for (var segmentIndex = 0; segmentIndex < segmentRows.Length; segmentIndex++)
            {
                var fields = segmentRows[segmentIndex];
                Assert.Equal(14, fields.Length);
                Assert.Equal(segmentIndex, int.Parse(fields[5], CultureInfo.InvariantCulture));
                var expected = fields.Skip(6).Select(Number).ToArray();
                var segment = actualPath.Segments[segmentIndex];
                var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(8, expected.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                currentStart = segment.EndPoint;
            }
            Assert.InRange(currentStart.DistanceTo(actualPath.StartPoint), 0d, 1e-6d);
        }
    }
}
