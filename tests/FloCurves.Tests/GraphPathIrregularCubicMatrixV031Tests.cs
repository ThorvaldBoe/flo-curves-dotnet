using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathIrregularCubicMatrixV031Tests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SeededIrregularSixCubicCollisionMatrixMatchesPinnedTagGraphs(bool reverseOperands)
    {
        var fixtureName = reverseOperands
            ? OperatingSystem.IsLinux()
                ? "graphpath-irregular-cubic-matrix-0.3.1-reverse-linux.csv"
                : "graphpath-irregular-cubic-matrix-0.3.1-reverse-windows.csv"
            : OperatingSystem.IsLinux()
                ? "graphpath-irregular-cubic-matrix-0.3.1-linux.csv"
                : "graphpath-irregular-cubic-matrix-0.3.1-windows.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in fixture)
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(240, records.Count);
        Assert.Equal(Enumerable.Range(0, 240).Select(NumberText), records.Select(record => record.Header[1]));
        foreach (var record in records)
        {
            Assert.Equal(80, record.Header.Length);
            var values = record.Header.Skip(4).Select(Number).ToArray();
            Assert.Equal(76, values.Length);
            var firstPath = BuildIrregularLoop(values, 0);
            var secondPath = BuildIrregularLoop(values, 38);
            if (record.Header[2] == "1") firstPath = firstPath.Reversed();
            if (record.Header[3] == "1") secondPath = secondPath.Reversed();
            var graph = reverseOperands
                ? GraphPath<Coord2, int>.FromPath(secondPath, 2)
                    .Collide(GraphPath<Coord2, int>.FromPath(firstPath, 1), 0.01d)
                : GraphPath<Coord2, int>.FromPath(firstPath, 1)
                    .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

            var countRow = record.Body.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
            Assert.Equal(NumberText(NumberInt(record.Header[1])), countRow[1]);
            Assert.Equal((nuint)NumberInt(countRow[2]), graph.NumPoints);
            var edgeRefs = graph.AllEdgeRefs().ToArray();
            Assert.Equal(NumberInt(countRow[3]), edgeRefs.Length);

            var pointRows = record.Body.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(graph.NumPoints, (nuint)pointRows.Length);
            for (var pointIndex = 0; pointIndex < pointRows.Length; pointIndex++)
            {
                var fields = pointRows[pointIndex];
                Assert.Equal(NumberText(NumberInt(record.Header[1])), fields[1]);
                Assert.Equal(pointIndex, NumberInt(fields[2]));
                var actual = graph.PointPosition((nuint)pointIndex);
                AssertNear(Number(fields[3]), actual.X, $"case {record.Header[1]} point {pointIndex} x");
                AssertNear(Number(fields[4]), actual.Y, $"case {record.Header[1]} point {pointIndex} y");
            }

            var edgeRows = record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(','))
                .GroupBy(fields => NumberInt(fields[2]))
                .ToDictionary(group => group.Key, group => group.ToArray());
            for (var pointIndex = 0; pointIndex < checked((int)graph.NumPoints); pointIndex++)
            {
                var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
                var expectedEdges = edgeRows.TryGetValue(pointIndex, out var saved) ? saved : [];
                Assert.Equal(expectedEdges.Length, actualEdges.Length);
                for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
                {
                    var fields = expectedEdges[edgeIndex];
                    Assert.Equal(10, fields.Length);
                    var actual = actualEdges[edgeIndex];
                    Assert.Equal(NumberText(NumberInt(record.Header[1])), fields[1]);
                    Assert.True((nuint)NumberInt(fields[2]) == actual.StartPointIndex,
                        $"case {record.Header[1]} point {pointIndex} edge {edgeIndex} start: expected {fields[2]}, actual {actual.StartPointIndex}");
                    Assert.True((nuint)NumberInt(fields[3]) == actual.EndPointIndex,
                        $"case {record.Header[1]} point {pointIndex} edge {edgeIndex} end: expected {fields[3]}, actual {actual.EndPointIndex}");
                    Assert.True(NumberInt(fields[4]) == actual.Label,
                        $"case {record.Header[1]} point {pointIndex} edge {edgeIndex} label: expected {fields[4]}, actual {actual.Label}");
                    var controls = actual.ControlPoints;
                    AssertNear(Number(fields[5]), controls.Control1.X, $"case {record.Header[1]} point {pointIndex} edge {edgeIndex} cp1.x");
                    AssertNear(Number(fields[6]), controls.Control1.Y, $"case {record.Header[1]} point {pointIndex} edge {edgeIndex} cp1.y");
                    AssertNear(Number(fields[7]), controls.Control2.X, $"case {record.Header[1]} point {pointIndex} edge {edgeIndex} cp2.x");
                    AssertNear(Number(fields[8]), controls.Control2.Y, $"case {record.Header[1]} point {pointIndex} edge {edgeIndex} cp2.y");
                    Assert.Equal(fields[9], actual.Kind.ToString());
                }
            }

            var followingRows = record.Body.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(edgeRefs.Length, followingRows.Length);
            for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
            {
                Assert.Equal(NumberText(NumberInt(record.Header[1])), followingRows[edgeIndex][1]);
                Assert.Equal(edgeIndex, NumberInt(followingRows[edgeIndex][2]));
                var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef(edgeRefs[edgeIndex]));
                if (followingRows[edgeIndex][3] == "none")
                    Assert.Equal(-1, actualFollowing);
                else
                    Assert.Equal(NumberInt(followingRows[edgeIndex][3]), actualFollowing);
            }
        }
    }

    private static BezierPath<Coord2> BuildIrregularLoop(double[] values, int offset)
    {
        var builder = BezierPathBuilder<Coord2>.Start(new(values[offset], values[offset + 1]));
        for (var segment = 0; segment < 6; segment++)
        {
            var index = offset + 2 + segment * 6;
            builder = builder.CurveTo(
                (new(values[index], values[index + 1]), new(values[index + 2], values[index + 3])),
                new(values[index + 4], values[index + 5]));
        }
        return builder.Build();
    }

    private static string NumberText(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static int NumberInt(string value) => int.Parse(value, CultureInfo.InvariantCulture);
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}
