using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class TupleBezierPathV031Tests
{
    [Fact]
    public void FromPointsAndTupleConversionRoundTripEmptyAndMultipleSegments()
    {
        var start = new Coord2(1d, 2d);
        var empty = TupleBezierPath<Coord2>.FromPoints(start, Array.Empty<PathSegment<Coord2>>());
        var emptyTuple = empty.ToTuple();

        Assert.Equal(start, emptyTuple.StartPoint);
        Assert.Empty(emptyTuple.Points);
        Assert.Empty(empty.Segments);

        var sourcePoints = new List<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)>
        {
            (new(2d, 2d), new(3d, 2d), new(4d, 2d)),
            (new(4d, 3d), new(4d, 4d), new(4d, 5d)),
            (new(3d, 5d), new(2d, 5d), new(1d, 5d))
        };
        var path = TupleBezierPath<Coord2>.FromTuple((start, sourcePoints));
        var segmentInput = path.Segments.ToArray();
        var fromPoints = TupleBezierPath<Coord2>.FromPoints(path.StartPoint, segmentInput);
        var roundTrip = fromPoints.ToTuple();

        Assert.Equal(start, roundTrip.StartPoint);
        Assert.Equal(sourcePoints, roundTrip.Points);
        Assert.Equal(segmentInput, fromPoints.Segments);
        Assert.Equal(3, fromPoints.ToCurves().Length);
        Assert.Equal(3, fromPoints.ToCurves<Curve<Coord2>>().Length);

        var builtInPath = BezierPath<Coord2>.FromPath(fromPoints);
        Assert.Equal(builtInPath.BoundingBox(), fromPoints.BoundingBox());
        Assert.Equal(builtInPath.FastBoundingBox(), fromPoints.FastBoundingBox());
        var genericBounds = fromPoints.BoundingBox<Bounds<Coord2>>();
        Assert.Equal(fromPoints.BoundingBox().Min, genericBounds.Min);
        Assert.Equal(fromPoints.BoundingBox().Max, genericBounds.Max);
        var genericFastBounds = fromPoints.FastBoundingBox<Bounds<Coord2>>();
        Assert.Equal(fromPoints.FastBoundingBox().Min, genericFastBounds.Min);
        Assert.Equal(fromPoints.FastBoundingBox().Max, genericFastBounds.Max);

        var reversed = fromPoints.Reversed();
        Assert.Equal(sourcePoints[^1].EndPoint, reversed.StartPoint);
        Assert.Equal(sourcePoints[^1].Control2, reversed.Points[0].Control1);
        var reversedBuiltIn = fromPoints.Reversed<BezierPath<Coord2>>();
        Assert.Equal(reversed.StartPoint, reversedBuiltIn.StartPoint);
        Assert.Equal(reversed.Segments.ToArray(), reversedBuiltIn.Segments.ToArray());

        Assert.Empty(empty.ToCurves());
        Assert.Equal((Coord2.Origin, Coord2.Origin), empty.BoundingBox());
        Assert.Equal((Coord2.Origin, Coord2.Origin), empty.FastBoundingBox());
        Assert.Equal(start, empty.Reversed().StartPoint);

        var built = BezierPathBuilder<Coord2>.Start(start)
            .LineTo(new Coord2(2d, 2d))
            .Build<TupleBezierPath<Coord2>>();
        Assert.Equal(new Coord2(2d, 2d), built.Segments[^1].EndPoint);
    }

    [Fact]
    public void TuplePathPreservesPublicMutationAndCloneCopiesItsSegmentList()
    {
        var path = new TupleBezierPath<Coord2>(new Coord2(0d, 0d), new List<(Coord2, Coord2, Coord2)>
        {
            (new Coord2(1d, 0d), new Coord2(2d, 0d), new Coord2(3d, 0d))
        });
        var clone = path.Clone();

        path.StartPoint = new Coord2(-1d, 0d);
        path.Points.Add((new Coord2(3d, 1d), new Coord2(3d, 2d), new Coord2(3d, 3d)));

        Assert.Equal(2, path.Segments.Count);
        Assert.Single(clone.Segments);
        Assert.Equal(new Coord2(0d, 0d), clone.StartPoint);
        Assert.NotSame(path.Points, clone.Points);
    }

    [Fact]
    public void GenericPathAlgorithmsConsumeTupleBackedPath()
    {
        var path = TupleBezierPath<Coord2>.FromTuple((new Coord2(0d, 0d), new()
        {
            (new Coord2(0d, 0d), new Coord2(0d, 2d / 3d), new Coord2(0d, 2d)),
            (new Coord2(2d / 3d, 2d), new Coord2(4d / 3d, 2d), new Coord2(2d, 2d)),
            (new Coord2(2d, 4d / 3d), new Coord2(2d, 2d / 3d), new Coord2(2d, 0d)),
            (new Coord2(4d / 3d, 0d), new Coord2(2d / 3d, 0d), new Coord2(0d, 0d))
        }));

        Assert.True(PathAlgorithms.IsClockwise(path));
        Assert.Equal(2, PathAlgorithms.IntersectsLine(path,
            (new Coord2(-1d, 1d), new Coord2(3d, 1d))).Count);
    }
}
