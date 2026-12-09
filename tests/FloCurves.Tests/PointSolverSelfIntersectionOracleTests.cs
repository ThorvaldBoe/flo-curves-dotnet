using System.Globalization;
using FloCurves;

namespace FloCurves.Tests;

public class PointSolverSelfIntersectionOracleTests
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [Fact]
    public void V031ReturnsPinnedFirstParameterForARepeatedLoopIntersection()
        => Compare(
            profile => FloCurves.V0_3_1.Bezier.Curve<Coord2>.FromPoints(Points(profile)[0],
                (Points(profile)[1], Points(profile)[2]), Points(profile)[3]),
            (curve, t) => curve.PointAtPos(t),
            (curve, point) => curve.TForPoint(point));

    [Fact]
    public void V080ReturnsPinnedFirstParameterForARepeatedLoopIntersection()
        => Compare(
            profile => FloCurves.V0_8_0.Bezier.Curve<Coord2>.FromPoints(Points(profile)[0],
                (Points(profile)[1], Points(profile)[2]), Points(profile)[3]),
            (curve, t) => curve.PointAtPos(t),
            (curve, point) => curve.TForPoint(point));

    private static void Compare<TCurve>(
        Func<int, TCurve> create,
        Func<TCurve, double, Coord2> pointAt,
        Func<TCurve, Coord2, double?> solve)
    {
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "point-solver-self-intersection.csv"))
            .Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(8, rows.Length);

        foreach (var row in rows)
        {
            var profile = int.Parse(row[0], Invariant);
            var t = double.Parse(row[1], Invariant);
            var curve = create(profile);
            var point = pointAt(curve, t);
            var expectedX = double.Parse(row[2], Invariant);
            var expectedY = double.Parse(row[3], Invariant);
            Assert.InRange(Math.Abs(point.X - expectedX), 0d, 1e-9d);
            Assert.InRange(Math.Abs(point.Y - expectedY), 0d, 1e-9d);

            var actual = solve(curve, point);
            if (row[4] == "none")
            {
                Assert.Null(actual);
                continue;
            }

            Assert.True(actual.HasValue, $"profile={profile}, query t={t:R}: Rust returned {row[4]}, C# returned none.");
            var expected = double.Parse(row[4], Invariant);
            Assert.InRange(Math.Abs(actual!.Value - expected), 0d, 1e-9d);
        }
    }

    private static Coord2[] Points(int profile)
    {
        // The base cubic is constructed so B(1/5) = B(4/5). Rust selects the first root for both points.
        Coord2[] points =
        [
            new(0d, 0d),
            new(-46d / 75d, -17d / 75d),
            new(-67d / 75d, -59d / 75d),
            new(4d / 25d, 8d / 25d)
        ];
        if (profile == 3)
            Array.Reverse(points);

        return points.Select(point => profile switch
        {
            0 or 3 => point,
            1 => new Coord2(point.X + 1e6d, point.Y - 2e6d),
            2 => new Coord2(-point.Y, point.X),
            _ => throw new ArgumentOutOfRangeException(nameof(profile))
        }).ToArray();
    }
}
