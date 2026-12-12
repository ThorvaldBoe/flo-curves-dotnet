using System.Globalization;
using FloCurves;

namespace FloCurves.Tests;

public class LineIntersectionRustOracleV031Tests
{
    [Fact]
    public void FiniteLineIntersectionsAtTheNearParallelBoundaryMatchPinnedRust031()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "line-intersections-0.3.1.csv"))
            .ToDictionary(line => line.Split(',')[0], line => line.Split(','));
        var horizontal = (Start: new Coord2(0d, 0d), End: new Coord2(1d, 0d));
        AssertResult("parallel-disjoint",
            FloCurves.V0_3_1.Line.LineOperations.TryLineIntersection(horizontal.Start, horizontal.End,
                new Coord2(0d, 1d), new Coord2(1d, 1d), out var parallelHit), parallelHit);

        foreach (var (name, delta) in new[]
        {
            ("below", Math.BitDecrement(2e-12d)),
            ("equal", 2e-12d),
            ("above", Math.BitIncrement(2e-12d))
        })
        {
            var shallow = (Start: new Coord2(0d, delta / 2d), End: new Coord2(1d, -delta / 2d));
            AssertResult($"line-line-divisor-{name}",
                FloCurves.V0_3_1.Line.LineOperations.TryLineIntersection(horizontal.Start, horizontal.End,
                    shallow.Start, shallow.End, out var hit), hit);
        }

        void AssertResult(string name, bool found, Coord2 point)
        {
            var fields = expected[name];
            Assert.Equal(fields[1] == "hit", found);
            if (!found) return;

            var expectedPoint = new Coord2(
                double.Parse(fields[2], CultureInfo.InvariantCulture),
                double.Parse(fields[3], CultureInfo.InvariantCulture));
            Assert.InRange(point.DistanceTo(expectedPoint), 0d, 1e-12d);
        }
    }
}
