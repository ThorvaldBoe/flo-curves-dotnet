using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class FatLineTests
{
    [Fact]
    public void DistanceToHorizontalLineIsSignedAndIndependentOfX()
    {
        var fatLine = Band(new(0d, 4d), new(5d, 4d), -2d, 3d);
        foreach (var x in new[] { 0d, 3d, 5d, 200d })
        {
            Assert.InRange(Math.Abs(fatLine.Distance(new Coord2(x, 8d)) - 4d), 0d, 0.0001d);
            Assert.InRange(Math.Abs(fatLine.Distance(new Coord2(x, 0d)) + 4d), 0d, 0.0001d);
        }
    }

    [Fact]
    public void FatLineBoundsIgnoreOneNaNControlDistanceLikeRustMinAndMax()
    {
        var curve = new BezierCurveCurveIntersection.Span<Coord2>(
            new(0d, 0d), new(1d, double.NaN), new(2d, 1d), new(3d, 0d), 0d, 1d);

        var fatLine = BezierCurveCurveIntersection.FatLine.FromCurve(curve);

        Assert.Equal(0d, fatLine.DMin);
        Assert.Equal(4d / 9d, fatLine.DMax, 12);
    }

    [Theory]
    [MemberData(nameof(ConvexHullCases))]
    public void DistanceCurveConvexHullMatchesTheUpstreamCases(Coord2[] controls, Coord2[] expected)
    {
        var hull = BezierCurveCurveIntersection.FatLine.ConvexHull(controls);
        Assert.Equal(expected.Length, hull.Length);
        for (var index = 0; index < expected.Length; index++)
            Assert.True(hull[index].DistanceTo(expected[index]) < 0.001d, $"Hull point {index}: {hull[index]} expected {expected[index]}");
    }

    [Fact]
    public void DistanceCurveUsesSignedLineDistanceAndUniformParameterControls()
    {
        var fatLine = Band(new(0d, 4d), new(5d, 4d), -2d, 3d);
        var line = Line(new(0d, 0d), new(5d, 8d));
        var distances = DistanceControls(fatLine, line);
        Assert.Equal(new Coord2(-4d, 0d), distances[0]);
        Assert.Equal(new Coord2(4d, 1d), distances[3]);
        Assert.Equal(new Coord2(-4d + 8d / 3d, 1d / 3d), distances[1]);
        Assert.Equal(new Coord2(-4d + 16d / 3d, 2d / 3d), distances[2]);
    }

    [Fact]
    public void ClipTFindsTheBandEntryAndExitForALine()
    {
        var fatLine = Band(new(0d, 4d), new(5d, 4d), -2d, 3d);
        var curve = Line(new(0d, 0d), new(5d, 8d));
        var clip = ClipT(fatLine, curve);
        Assert.NotNull(clip);
        Assert.InRange(Math.Abs(clip.Value.Min - 0.25d), 0d, 0.0001d);
        Assert.InRange(Math.Abs(clip.Value.Max - 0.875d), 0d, 0.0001d);
    }

    [Fact]
    public void IterativeClippingConvergesToTheTwoBandBoundaries()
    {
        var fatLine = Band(new(0d, 4d), new(5d, 4d), -2d, 3d);
        var curve = Curve(new(0d, 0d), new(0d, 5d), new(5d, 4d), new(5d, 8d));
        var clippedFiveTimes = Refine(fatLine, curve, 5);
        Assert.InRange(Math.Abs(clippedFiveTimes.StartPoint.Y - 2d), 0d, 0.0001d);
        Assert.InRange(Math.Abs(clippedFiveTimes.EndPoint.Y - 7d), 0d, 0.0001d);
        var clippedHundredTimes = Refine(fatLine, curve, 100);
        Assert.InRange(Math.Abs(clippedHundredTimes.StartPoint.Y - 2d), 0d, 0.0001d);
        Assert.InRange(Math.Abs(clippedHundredTimes.EndPoint.Y - 7d), 0d, 0.0001d);
    }

    [Fact]
    public void ClipKeepsCurvesInsideWideBandAndClipsOnlyTheOutsideEnd()
    {
        var curve = Curve(new(0d, 0d), new(0d, 5d), new(5d, 4d), new(5d, 8d));
        var wholeBand = Band(new(0d, 4d), new(5d, 4d), -16d, 16d);
        var unchangedResult = Clip(wholeBand, curve);
        Assert.True(unchangedResult.HasValue);
        var unchanged = unchangedResult.Value;
        Assert.True(unchanged.StartPoint.DistanceTo(curve.StartPoint) < 0.0001d);
        Assert.True(unchanged.EndPoint.DistanceTo(curve.EndPoint) < 0.0001d);

        var startInsideResult = Clip(Band(new(0d, 4d), new(5d, 4d), -16d, 3d), curve);
        Assert.True(startInsideResult.HasValue);
        var startInside = startInsideResult.Value;
        Assert.True(startInside.StartPoint.DistanceTo(curve.StartPoint) < 0.0001d);
        Assert.True(startInside.EndPoint.X <= 5d && startInside.EndPoint.Y <= 8d);

        var endInsideResult = Clip(Band(new(0d, 4d), new(5d, 4d), -2d, 16d), curve);
        Assert.True(endInsideResult.HasValue);
        var endInside = endInsideResult.Value;
        Assert.True(endInside.EndPoint.DistanceTo(curve.EndPoint) < 0.0001d);
        Assert.True(endInside.StartPoint.X >= 0d && endInside.StartPoint.Y >= 0d);
    }

    [Fact]
    public void ClipReturnsNullWhenTheCurveIsOutsideTheFatLine()
    {
        var fatLine = Band(new(0d, 20d), new(5d, 20d), -2d, 2d);
        var curve = Curve(new(0d, 0d), new(0d, 5d), new(5d, 4d), new(5d, 8d));
        Assert.Null(Clip(fatLine, curve));
    }

    [Theory]
    [MemberData(nameof(CurveClipCases))]
    public void FatLineDoesNotRemoveKnownIntersectionRegions(Coord2[] against, Coord2[] candidate, double minStartX, double minEndX)
    {
        var reference = FromControls(against);
        var curve = FromControls(candidate);
        var fatLine = BezierCurveCurveIntersection.FatLine.FromCurve(ToSpan(reference));
        var clip = ClipT(fatLine, curve);
        Assert.NotNull(clip);
        Assert.True(curve.PointAtPos(clip.Value.Min).X < minStartX);
        Assert.True(curve.PointAtPos(clip.Value.Max).X > minEndX);
    }

    public static IEnumerable<object[]> ConvexHullCases()
    {
        yield return new object[]
        {
            new[] { new Coord2(1, 0), new Coord2(5, 1d / 3d), new Coord2(6, 2d / 3d), new Coord2(4, 1) },
            new[] { new Coord2(1, 0), new Coord2(5, 1d / 3d), new Coord2(6, 2d / 3d), new Coord2(4, 1) }
        };
        yield return new object[]
        {
            new[] { new Coord2(1, 0), new Coord2(4, 1d / 3d), new Coord2(3, 2d / 3d), new Coord2(4, 1) },
            new[] { new Coord2(1, 0), new Coord2(4, 1d / 3d), new Coord2(4, 1) }
        };
        yield return new object[]
        {
            new[] { new Coord2(1, 0), new Coord2(4, 1d / 3d), new Coord2(8, 2d / 3d), new Coord2(4, 1) },
            new[] { new Coord2(1, 0), new Coord2(8, 2d / 3d), new Coord2(4, 1) }
        };
        yield return new object[]
        {
            new[] { new Coord2(1, 0), new Coord2(4, 1d / 3d), new Coord2(1, 2d / 3d), new Coord2(4, 1) },
            new[] { new Coord2(1, 0), new Coord2(4, 1d / 3d), new Coord2(4, 1), new Coord2(1, 2d / 3d) }
        };
    }

    public static IEnumerable<object[]> CurveClipCases()
    {
        yield return new object[]
        {
            new[] { new Coord2(67.25, 113.48), new Coord2(146.18, 85.98), new Coord2(109.35, 211.01), new Coord2(181.38, 199.44) },
            new[] { new Coord2(10, 100), new Coord2(90, 30), new Coord2(40, 140), new Coord2(220, 220) }, 81.79d, 179.86d
        };
        yield return new object[]
        {
            new[] { new Coord2(77.5, 103.75), new Coord2(97.5, 132.5), new Coord2(130, 180), new Coord2(220, 220) },
            new[] { new Coord2(67.25, 113.48), new Coord2(155.03, 82.90), new Coord2(99.65, 240.93), new Coord2(210, 190) }, 81.79d, 179.86d
        };
        yield return new object[]
        {
            new[] { new Coord2(81.248, 109.971), new Coord2(118.038, 104.934), new Coord2(122.245, 142.970), new Coord2(134.936, 171.219) },
            new[] { new Coord2(80.317, 107.796), new Coord2(82.851, 111.424), new Coord2(85.591, 115.301), new Coord2(88.615, 119.383) }, 81.79d, 81.78d
        };
        yield return new object[]
        {
            new[] { new Coord2(80.317, 107.796), new Coord2(82.851, 111.424), new Coord2(85.591, 115.301), new Coord2(88.615, 119.383) },
            new[] { new Coord2(81.248, 109.971), new Coord2(118.038, 104.934), new Coord2(122.245, 142.970), new Coord2(134.936, 171.219) }, 81.79d, 81.78d
        };
    }

    private static BezierCurveCurveIntersection.FatLine Band(Coord2 lineStart, Coord2 lineEnd, double dMin, double dMax)
        => BezierCurveCurveIntersection.FatLine.FromBand(lineStart, lineEnd, dMin, dMax);

    private static Curve<Coord2> Line(Coord2 start, Coord2 end)
        => Curve<Coord2>.FromPoints(start, (start + (end - start) * (1d / 3d), start + (end - start) * (2d / 3d)), end);

    private static Curve<Coord2> Curve(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end)
        => Curve<Coord2>.FromPoints(start, (control1, control2), end);

    private static BezierCurveCurveIntersection.Span<Coord2> ToSpan(Curve<Coord2> curve)
        => new(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, 0d, 1d);

    private static Curve<Coord2> FromControls(Coord2[] points) => Curve(points[0], points[1], points[2], points[3]);

    private static (double Min, double Max)? ClipT(BezierCurveCurveIntersection.FatLine fatLine, Curve<Coord2> curve)
        => fatLine.ClipT(ToSpan(curve));

    private static Curve<Coord2>? Clip(BezierCurveCurveIntersection.FatLine fatLine, Curve<Coord2> curve)
    {
        var interval = ClipT(fatLine, curve);
        return interval is { } t ? new CurveSection<Coord2>(curve, t.Min, t.Max).ToCurve() : null;
    }

    private static Coord2[] DistanceControls(BezierCurveCurveIntersection.FatLine fatLine, Curve<Coord2> curve)
        =>
        [
            new(fatLine.Distance(curve.StartPoint), 0d),
            new(fatLine.Distance(curve.ControlPoints.Control1), 1d / 3d),
            new(fatLine.Distance(curve.ControlPoints.Control2), 2d / 3d),
            new(fatLine.Distance(curve.EndPoint), 1d)
        ];

    private static Curve<Coord2> Refine(BezierCurveCurveIntersection.FatLine fatLine, Curve<Coord2> curve, int count)
    {
        var current = curve;
        for (var index = 0; index < count; index++) current = Clip(fatLine, current) ?? throw new Xunit.Sdk.XunitException("Fat-line unexpectedly rejected an intersecting curve.");
        return current;
    }
}
