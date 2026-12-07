using FloCurves;
using FloCurves.Geometry;
using Coord2 = FloCurves.Coord2;
using Line031 = FloCurves.V0_3_1.Line;
using Path031 = FloCurves.V0_3_1.Bezier.Path;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class TupleLineV031Tests
{
    [Fact]
    public void TupleLineAdaptsAndConvertsToTheTupleRepresentation()
    {
        (Coord2 Start, Coord2 End) points = (new(0d, 0d), new(2d, 2d));
        Line031.TupleLine<Coord2> line = points;
        Line031.ILine<Line031.TupleLine<Coord2>, Coord2> contract = line;

        Assert.Equal(new Coord2(1d, 1d), Line031.TupleLineExtensions.PointAtPos(points, 0.5d));
        Assert.Equal(0.5d, Line031.TupleLineExtensions.PosForPoint(points, new Coord2(1d, 1d)));
        Assert.Equal(new Coord2(1d, 1d), contract.PointAtPos(0.5d));
        Assert.Equal(0d, contract.PosForPoint(new Coord2(0d, 2d)));
        Assert.Equal(points, (ValueTuple<Coord2, Coord2>)line);
        Assert.Equal(points, new Line031.TupleLine<Coord2>(points).Points);
    }

    [Fact]
    public void TupleLineSupportsTwoDimensionalOperationsAndConversion()
    {
        (Coord2 Start, Coord2 End) horizontal = (new(-2d, 5d), new(12d, 5d));
        var line = new Line031.Line<Coord2>(horizontal.Start, horizontal.End);
        Assert.Equal(line.Coefficients(), Line031.Line2DExtensions.Coefficients(horizontal));
        Assert.Equal(line.DistanceTo(new Coord2(4d, 3d)), Line031.Line2DExtensions.DistanceTo(horizontal, new Coord2(4d, 3d)));
        Assert.Equal(line.WhichSide(new Coord2(4d, 3d)), Line031.Line2DExtensions.WhichSide(horizontal, new Coord2(4d, 3d)));

        Assert.True(Line031.LineOperations.TryLineIntersection<Coord2>(
            (new(0d, 0d), new(2d, 2d)), (new(0d, 2d), new(2d, 0d)), out var hit));
        Assert.Equal(new Coord2(1d, 1d), hit);

        Assert.True(Line031.LineOperations.TryClipToBounds<Coord2>(horizontal,
            new Coord2(0d, 0d), new Coord2(10d, 10d), out var clipped));
        Assert.Equal(new Coord2(0d, 5d), clipped.Start);
        Assert.Equal(new Coord2(10d, 5d), clipped.End);

        var curve = Line031.LineOperations.ToBezierCurve<Curve031, Coord2>(horizontal);
        Assert.Equal(horizontal.Start, curve.StartPoint);
        Assert.Equal(horizontal.End, curve.EndPoint);
        var genericCurve = Line031.LineOperations.ToBezierCurve<Curve031, Line031.TupleLine<Coord2>, Coord2>(
            new Line031.TupleLine<Coord2>(horizontal));
        Assert.Equal(curve, genericCurve);
    }

    [Fact]
    public void TupleLinesWorkWithPathAndGraphQueries()
    {
        var path = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(4d, 0d)).LineTo(new(4d, 4d)).LineTo(new(0d, 4d)).LineTo(new(0d, 0d)).Build();
        var query = (Start: new Coord2(-1d, 2d), End: new Coord2(5d, 2d));

        Assert.Equal(2, Path031.PathAlgorithms.IntersectsLine(path, query).Count);
        Assert.Equal(2, Path031.PathAlgorithms.IntersectsRay(path, query).Count);

        var graph = Path031.GraphPath<Coord2, int>.FromPath(path, 1);
        Assert.Equal(2, graph.RayCollisions(query).Count);
    }
}
