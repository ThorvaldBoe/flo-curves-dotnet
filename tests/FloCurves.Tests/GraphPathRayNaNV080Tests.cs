using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathRayNaNV080Tests
{
    [Fact]
    public void RayAndCurveSolverRejectNaNRootsButKeepFiniteClosingEdge()
    {
        var start = new Coord2(0d, -1d);
        var control1 = new Coord2(0.5d, double.NaN);
        var control2 = new Coord2(1.5d, 0.5d);
        var end = new Coord2(2d, 1d);
        var curve = Curve<Coord2>.FromPoints(start, (control1, control2), end);
        var ray = (Start: new Coord2(-1d, 0d), End: new Coord2(3d, 0d));

        Assert.Empty(BezierAlgorithms.CurveIntersectsRay(curve, ray));

        var path = BezierPath<Coord2>.FromPoints(start,
        [new PathSegment<Coord2>(control1, control2, end)]);
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        var collisions = graph.RayCollisions(ray.Start, ray.End);
        var closingEdge = Assert.Single(collisions);
        Assert.Equal(1d, closingEdge.Position.X, 12);
        Assert.Equal(0d, closingEdge.Position.Y, 12);
        Assert.True(double.IsFinite(closingEdge.CurveT));
        Assert.True(double.IsFinite(closingEdge.LineT));
    }
}
