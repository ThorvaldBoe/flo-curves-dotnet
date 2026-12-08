using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Line;

namespace FloCurves.Tests;

public class CurveOffsetQualityV080Tests
{
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    [InlineData(6)] [InlineData(7)] [InlineData(8)] [InlineData(9)] [InlineData(10)] [InlineData(11)] [InlineData(12)]
    public void OffsetAccuracyMatchesPinnedRustFixtureThresholds(int fixture)
    {
        var (curve, initial, final, expectedOffset, maxError) = Fixture(fixture);
        var output = CurveOffset.Offset(curve, initial, final);
        Assert.NotEmpty(output);
        Assert.True(MaxOffsetError(curve, output, expectedOffset.Initial, expectedOffset.Final) <= maxError,
            $"fixture {fixture} exceeded the upstream max-error threshold of {maxError}");
    }

    private static (Curve<Coord2> Curve, double Initial, double Final, (double Initial, double Final) Expected, double Error) Fixture(int fixture)
    {
        return fixture switch
        {
            0 => (C(new(412, 500), new(412, 500), new(163, 504), new(308, 665)), 10, 10, (10, 10), 3.5),
            1 => (C(new(412, 500), new(163, 589), new(308, 665), new(308, 665)), 10, 10, (10, 10), 10),
            2 => (C(new(412, 500), new(163, 589), new(163, 504), new(308, 665)), 10, 10, (10, 10), 2),
            3 => (C(new(110, 110), new(110, 300), new(500, 300), new(500, 110)), 10, 10, (10, 10), 2),
            4 => (C(new(516.170654296875, 893.27001953125), new(445.1522921545783, 856.2028149461783), new(447.7831664737134, 878.3276285260063), new(450.51018453430754, 901.260980294519)), 10, 10, (10, 10), 2),
            5 => (C(new(987.7637, 993.9645), new(991.1699, 994.0231), new(1043.5605, 853.44885), new(1064.9473, 994.277)), 10, 10, (10, 10), 10),
            6 => (C(new(170.83203, 534.28906), new(140.99219, 492.1289), new(0.52734375, 478.67188), new(262.95313, 533.2656)), 10, 10, (10, 10), 12),
            7 => (C(new(170.83203, 534.28906), new(140.99219, 492.1289), new(0.52734375, 478.67188), new(262.95313, 533.2656)), -2, -2, (2, 2), 4),
            8 => (C(new(170.83203, 534.28906), new(35.15625, 502.65625), new(0.52734375, 478.67188), new(262.95313, 533.2656)), 2, 2, (2, 2), 2),
            9 => (C(new(170.83203, 534.28906), new(35.15625, 502.65625), new(0.52734375, 478.67188), new(262.95313, 533.2656)), -10, -10, (10, 10), 1),
            10 => (C(new(412, 500), new(163, 589), new(163, 504), new(308, 665)), 10, 40, (10, 40), 2),
            11 => (C(new(110, 110), new(110, 300), new(500, 300), new(500, 110)), 10, 40, (10, 40), 6),
            12 => (C(new(516.170654296875, 893.27001953125), new(445.1522921545783, 856.2028149461783), new(447.7831664737134, 878.3276285260063), new(450.51018453430754, 901.260980294519)), 10, 40, (10, 40), 15),
            _ => throw new ArgumentOutOfRangeException(nameof(fixture))
        };
    }

    [Fact]
    public void MovingCurveWithCoincidentControlEndpointsProducesOneOffsetSegment()
    {
        var source = C(new(163d, 579d), new(163d, 579d), new(405d, 684d), new(405d, 684d));
        var offset = CurveOffset.Offset(source, 10d, 10d);
        var result = Assert.Single(offset);
        var controls = result.ControlPoints;
        var controlLine = (controls.Control1, controls.Control2);
        Assert.True(controlLine.DistanceTo(result.StartPoint) < 0.01d);
        Assert.True(controlLine.DistanceTo(result.EndPoint) < 0.01d);
        Assert.True(MaxOffsetError(source, offset, 10d, 10d) <= 1d);
    }

    [Fact]
    public void LooseSamplingToleranceFitsQuarterCircleWithOneCubic()
    {
        var source = new FloCurves.V0_8_0.Arc.Circle<Coord2>(new(0d, 0d), 100d)
            .Arc(0d, Math.PI / 2d).ToBezierCurve();
        var offset = CurveOffset.OffsetLmsSampling(source, _ => 10d, _ => 0d, 20, 1d);
        Assert.Single(offset!);
    }

    private static Curve<Coord2> C(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end)
        => Curve<Coord2>.FromPoints(start, (control1, control2), end);

    private static double MaxOffsetError(Curve<Coord2> source, IReadOnlyList<Curve<Coord2>> offsets,
        double initialOffset, double finalOffset)
    {
        var maxError = 0d;
        (double ExpectedOffset, Coord2 Point)? lastClosest = null;
        foreach (var offset in offsets)
        for (var step = 1; step <= 99; step++)
        {
            var t = step / 100d;
            var point = offset.PointAtPos(t);
            var normal = offset.NormalAtPos(t);
            var intersections = BezierAlgorithms.CurveIntersectsRay(source, (point, point + normal));
            var minError = double.MaxValue;
            if (lastClosest is { } last)
                minError = Math.Min(minError, Math.Abs(point.DistanceTo(last.Point) - last.ExpectedOffset));

            foreach (var (curveT, _, intersection) in intersections)
            {
                var expected = (finalOffset - initialOffset) * curveT + initialOffset;
                var error = Math.Abs(intersection.DistanceTo(point) - expected);
                if (error < minError)
                {
                    minError = error;
                    lastClosest = (expected, intersection);
                }
            }
            if (minError < double.MaxValue) maxError = Math.Max(maxError, minError);
        }
        return maxError;
    }
}
