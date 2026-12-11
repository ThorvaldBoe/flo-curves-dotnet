using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Line;

namespace FloCurves.Tests;

public class TupleLineV080Tests
{
    [Fact]
    public void TupleLineAdaptsAndRoundTripsValueTuples()
    {
        var tuple = (Start: new Coord2(1d, 2d), End: new Coord2(5d, 6d));
        TupleLine<Coord2> line = tuple;
        (Coord2 Start, Coord2 End) roundTrip = line;

        Assert.Equal(tuple, line.Points);
        Assert.Equal(tuple, line.ToTuple());
        Assert.Equal(tuple, roundTrip);
        Assert.Equal(new Coord2(3d, 4d), tuple.PointAtPos(0.5d));
        Assert.Equal(0.5d, tuple.PosForPoint(new Coord2(3d, 4d)), 8);
    }

    [Fact]
    public void TupleLineExtensionsAndOperationsAcceptTuplesDirectly()
    {
        var horizontal = (Start: new Coord2(0d, 0d), End: new Coord2(10d, 0d));
        var vertical = (Start: new Coord2(5d, -5d), End: new Coord2(5d, 5d));
        var horizontalLine = new Line<Coord2>(horizontal.Start, horizontal.End);

        Assert.Equal(horizontalLine.Coefficients(), Line2DExtensions.Coefficients(horizontal));
        Assert.Equal(horizontalLine.UnnormalizedCoefficients(), Line2DExtensions.UnnormalizedCoefficients(horizontal));
        Assert.Equal(horizontalLine.Coefficients(), LineOperations.Coefficients(horizontal.Start, horizontal.End));
        Assert.Equal(horizontalLine.UnnormalizedCoefficients(), LineOperations.UnnormalizedCoefficients(horizontal.Start, horizontal.End));
        Assert.Equal(0d, horizontal.Angle(), 8);
        Assert.Equal(1.5d * Math.PI, horizontal.AngleTo(vertical), 8);
        Assert.Equal(-1, horizontal.WhichSide(new Coord2(0d, 1d)));
        Assert.InRange(Math.Abs(horizontal.DistanceTo(new Coord2(3d, 2d)) - 2d), 0d, 1e-12);
        Assert.True(LineOperations.TryLineIntersection(horizontal, vertical, out var intersection));
        Assert.Equal(new Coord2(5d, 0d), intersection);
        Assert.True(LineOperations.TryLineRayIntersection(horizontal, vertical, out _));
        Assert.True(LineOperations.TryRayIntersection(horizontal, vertical, out _));
        Assert.True(LineOperations.TryClipToBounds(
            (new Coord2(-1d, 1d), new Coord2(3d, 1d)),
            new Coord2(0d, 0d), new Coord2(2d, 2d), out var clipped));
        Assert.Equal(new Coord2(0d, 1d), clipped.Start);
        Assert.Equal(new Coord2(2d, 1d), clipped.End);
    }

    [Fact]
    public void TupleLinesWorkWithCurveAndPathFactories()
    {
        var tuple = (Start: new Coord2(0d, 0d), End: new Coord2(1d, 0d));
        var curve = LineOperations.ToBezierCurve<Curve<Coord2>, Coord2>(tuple);
        var defaultCurve = tuple.ToBezierCurve();
        var selectedCurve = tuple.AsLine().ToBezierCurve<Curve<Coord2>>();
        Assert.Equal(curve.StartPoint, defaultCurve.StartPoint);
        Assert.Equal(curve.EndPoint, selectedCurve.EndPoint);
        Assert.Equal(tuple.Start, curve.StartPoint);
        Assert.Equal(tuple.End, curve.EndPoint);

        var path = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d)).LineTo(new Coord2(1d, 0d)).Build();
        var intersections = PathAlgorithms.IntersectsLine(
            path, (new Coord2(0.5d, -1d), new Coord2(0.5d, 1d)));
        Assert.NotEmpty(intersections);

        var square = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(0d, 2d)).LineTo(new Coord2(2d, 2d))
            .LineTo(new Coord2(2d, 0d)).LineTo(new Coord2(0d, 0d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(square, 1);
        Assert.NotEmpty(graph.RayCollisions((new Coord2(-1d, 1d), new Coord2(3d, 1d))));
    }
}
