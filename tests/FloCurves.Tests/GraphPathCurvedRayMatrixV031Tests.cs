using System.Globalization;
using FloCurves;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathCurvedRayMatrixV031Tests
{
    [Fact]
    public void RaysThroughOverlappingCurvedGraphBranchesMatchPinnedRust031Tuples()
    {
        var fixtureName = OperatingSystem.IsWindows()
            ? "graph-ray-curved-branches-0.3.1-windows.csv"
            : "graph-ray-curved-branches-0.3.1-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var expectedByCase = fixture.Select(line => line.Split(','))
            .GroupBy(fields => fields[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);

        var first = GraphPath<Coord2, int>.FromPath(
            new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath(), 1);
        var second = GraphPath<Coord2, int>.FromPath(
            new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(12.9d, 5d), 4d).ToPath(), 2);
        var graph = first.Collide(second, 0.01d);
        var directions = new (string Name, double X, double Y)[]
        {
            ("h", 1d, 0d), ("v", 0d, 1d), ("d1", 1d, 1d), ("d2", 1d, -1d)
        };
        var cases = new List<(string Id, Coord2 Start, Coord2 End)>();

        for (var pointIndex = 0; pointIndex < checked((int)graph.NumPoints); pointIndex++)
        {
            if (graph.EdgesForPoint((nuint)pointIndex).Count() < 2) continue;

            var point = graph.PointPosition((nuint)pointIndex);
            foreach (var (name, dx, dy) in directions)
            foreach (var (side, sign) in new[] { ("neg", -1d), ("pos", 1d) })
            {
                var start = new Coord2(point.X + sign * dx * 2d, point.Y + sign * dy * 2d);
                var end = new Coord2(point.X + sign * dx, point.Y + sign * dy);
                cases.Add(($"node{pointIndex}_{name}_{side}", start, end));
            }
        }

        Assert.Equal(expectedByCase.Keys.OrderBy(name => name, StringComparer.Ordinal),
            cases.Select(testCase => testCase.Id).OrderBy(name => name, StringComparer.Ordinal));
        var edgeOrdinals = graph.AllEdgeRefs()
            .Select((edge, index) => (edge, index))
            .ToDictionary(item => item.edge, item => item.index);

        foreach (var testCase in cases)
        {
            var rows = expectedByCase[testCase.Id];
            var expectedCount = int.Parse(rows[0][2], CultureInfo.InvariantCulture);
            var expectedHits = rows.Where(fields => fields[0] == "hit").ToArray();
            var actual = graph.RayCollisions(testCase.Start, testCase.End);

            Assert.Equal(expectedCount, actual.Count);
            Assert.Equal(expectedCount, expectedHits.Length);
            for (var index = 0; index < expectedCount; index++)
            {
                var expected = expectedHits[index];
                var hit = actual[index];
                Assert.Equal(index, int.Parse(expected[2], CultureInfo.InvariantCulture));
                Assert.Equal(expected[3] == "1", hit.Collision.IsIntersection);
                Assert.Equal(int.Parse(expected[4], CultureInfo.InvariantCulture), edgeOrdinals[hit.Collision.Edge]);
                AssertNear(double.Parse(expected[5], CultureInfo.InvariantCulture), hit.CurveT);
                AssertNear(double.Parse(expected[6], CultureInfo.InvariantCulture), hit.LineT);
                AssertNear(double.Parse(expected[7], CultureInfo.InvariantCulture), hit.Position.X);
                AssertNear(double.Parse(expected[8], CultureInfo.InvariantCulture), hit.Position.Y);
            }
        }
    }

    private static void AssertNear(double expected, double actual)
        => Assert.InRange(Math.Abs(actual - expected), 0d, 1e-8d);
}
