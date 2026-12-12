using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Line;

namespace FloCurves.Tests;

public class LineIntersectionRustOracleV080Tests
{
    [Fact]
    public void LineAndRayIntersectionCasesMatchThePinnedRust080Oracle()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "line-intersections-0.8.0.csv"))
            .ToDictionary(line => line.Split(',')[0], line => line.Split(','));

        AssertLineLine("line-line-endpoint",
            new(-1d, 0d), new(1d, 0d), new(0d, 1d), new(0d, 0d));
        AssertLineLine("line-line-interior",
            new(10d, 20d), new(50d, 60d), new(10d, 45d), new(50d, 35d));
        AssertLineLine("line-line-disjoint",
            new(12d, 13d), new(24d, 30d), new(1d, 1d), new(0d, -1d));
        AssertLineRay("line-ray",
            new(10d, 20d), new(50d, 60d), new(10d, 45d), new(14d, 44d));
        AssertLineRay("line-ray-behind-origin",
            new(-1d, 0d), new(1d, 0d), new(0d, 1d), new(0d, 2d));
        AssertRayRay("ray-ray",
            new(10d, 20d), new(50d, 60d), new(10d, 45d), new(14d, 44d));
        AssertRayRay("ray-ray-behind-both-origins",
            new(0d, 0d), new(-1d, 0d), new(2d, 1d), new(2d, 2d));
        AssertRayRay("ray-ray-near-parallel",
            new(0d, 0d), new(1d, 0d), new(0d, 1e-12d), new(1d, 0d));

        foreach (var (name, delta) in new[]
        {
            ("below", Math.BitDecrement(2e-12d)),
            ("equal", 2e-12d),
            ("above", Math.BitIncrement(2e-12d))
        })
        {
            var line = (Start: new Coord2(0d, 0d), End: new Coord2(1d, 0d));
            var shallow = (Start: new Coord2(0d, delta / 2d), End: new Coord2(1d, -delta / 2d));
            AssertLineLine($"line-line-divisor-{name}", line.Start, line.End, shallow.Start, shallow.End);
            AssertLineRay($"line-ray-divisor-{name}", line.Start, line.End, shallow.Start, shallow.End);
            AssertRayRay($"ray-ray-divisor-{name}", line.Start, line.End, shallow.Start, shallow.End);
        }

        void AssertLineLine(string name, Coord2 a0, Coord2 a1, Coord2 b0, Coord2 b1)
            => AssertResult(name, LineOperations.TryLineIntersection(a0, a1, b0, b1, out var point), point);

        void AssertLineRay(string name, Coord2 a0, Coord2 a1, Coord2 b0, Coord2 b1)
            => AssertResult(name, LineOperations.TryLineRayIntersection(a0, a1, b0, b1, out var point), point);

        void AssertRayRay(string name, Coord2 a0, Coord2 a1, Coord2 b0, Coord2 b1)
            => AssertResult(name, LineOperations.TryRayIntersection(a0, a1, b0, b1, out var point), point);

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
