using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class BezierCurveCurveIntersectionEndpointV080Tests
{
    [Fact]
    public void NearEndpointRootUsesPinnedRustShortSectionFallback()
    {
        var source = Curve<Coord2>.FromPoints(new(-1.6653345369377348e-16, 4.218847493575595e-15),
            (new(-2.627082562299434, 1.9497595264191703), new(-5.254165124598857, 3.899519052838331)), new(-8.660254037844387, 5d));
        var target = Curve<Coord2>.FromPoints(new(-10d, 0d), (new(-3d, 1.5d), new(3d, -1.5d)), new(10d, 0d));
        var hits = BezierAlgorithms.CurveIntersectsCurveClip(source, target, 0.01d);

        var hit = Assert.Single(hits);
        Assert.InRange(Math.Abs(hit.FirstT - 0.0031827806295266995d), 0d, 1e-14d);
        Assert.InRange(Math.Abs(hit.SecondT - 0.5000000000000004d), 0d, 1e-14d);
    }
}
