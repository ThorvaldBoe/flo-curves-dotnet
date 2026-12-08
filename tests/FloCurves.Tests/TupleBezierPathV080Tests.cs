using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;
using Coord3 = FloCurves.V0_8_0.Geometry.Coord3;

namespace FloCurves.Tests;

public class TupleBezierPathV080Tests
{
    [Fact]
    public void EmptyTuplePathRoundTripsAndCanBeCreatedThroughTheFactoryContract()
    {
        var source = (StartPoint: new Coord2(3d, 4d),
            Segments: new List<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)>());

        var path = TupleBezierPath<Coord2>.FromTuple(source);
        var roundTrip = path.ToTuple();
        var factoryPath = CreateFromFactory<TupleBezierPath<Coord2>, Coord2>(path);

        Assert.Equal(source.StartPoint, path.StartPoint);
        Assert.Empty(roundTrip.Segments);
        Assert.Same(source.Segments, roundTrip.Segments);
        Assert.Empty(factoryPath.CubicSegments);
        Assert.Equal((Coord2.Origin, Coord2.Origin), path.BoundingBox());
        Assert.Equal((Coord2.Origin, Coord2.Origin), path.FastBoundingBox());
    }

    [Fact]
    public void MultipleTupleSegmentsRoundTripAndCloneLikeTheRustOwnedVector()
    {
        var sourceSegments = new List<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)>
        {
            (new(1d, 0d), new(2d, 0d), new(3d, 0d)),
            (new(3d, 1d), new(3d, 2d), new(3d, 3d))
        };
        var source = (StartPoint: new Coord2(0d, 0d), Segments: sourceSegments);

        var path = TupleBezierPath<Coord2>.FromTuple(source);
        var roundTrip = path.ToTuple();
        var clone = path.Clone();

        Assert.Equal(source.StartPoint, roundTrip.StartPoint);
        Assert.Equal(source.Segments, roundTrip.Segments);
        Assert.Same(sourceSegments, path.CubicSegments);
        Assert.NotSame(path.CubicSegments, clone.CubicSegments);

        path.CubicSegments[0] = (new(9d, 9d), new(9d, 9d), new(9d, 9d));
        Assert.Equal(new Coord2(3d, 0d), clone.CubicSegments[0].EndPoint);

        var replacement = new List<(Coord2 Control1, Coord2 Control2, Coord2 EndPoint)>();
        path.CubicSegments = replacement;
        Assert.Same(replacement, path.ToTuple().Segments);
        Assert.Empty(path.Segments);
    }

    [Fact]
    public void TuplePathIteratorUsesSnapshotWhenTheOwnedVectorChanges()
    {
        var first = (Control1: new Coord2(1d, 0d), Control2: new Coord2(2d, 0d), EndPoint: new Coord2(3d, 0d));
        var second = (Control1: new Coord2(3d, 1d), Control2: new Coord2(3d, 2d), EndPoint: new Coord2(3d, 3d));
        var path = new TupleBezierPath<Coord2>(Coord2.Origin, new List<(Coord2, Coord2, Coord2)> { first, second });
        using var iterator = path.GetSegments().GetEnumerator();

        Assert.True(iterator.MoveNext());
        Assert.Equal(new PathSegment<Coord2>(first.Control1, first.Control2, first.EndPoint), iterator.Current);

        path.CubicSegments[1] = (Coord2.Origin, Coord2.Origin, Coord2.Origin);
        path.CubicSegments.Add((Coord2.Origin, Coord2.Origin, Coord2.Origin));

        Assert.True(iterator.MoveNext());
        Assert.Equal(new PathSegment<Coord2>(second.Control1, second.Control2, second.EndPoint), iterator.Current);
        Assert.False(iterator.MoveNext());
    }

    [Fact]
    public void TupleBackedPathWorksWithGenericPathAlgorithms()
    {
        var path = TupleBezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
        [
            (new Coord2(4d / 3d, 0d), new Coord2(8d / 3d, 0d), new Coord2(4d, 0d)),
            (new Coord2(4d, 4d / 3d), new Coord2(4d, 8d / 3d), new Coord2(4d, 4d)),
            (new Coord2(8d / 3d, 4d), new Coord2(4d / 3d, 4d), new Coord2(0d, 4d)),
            (new Coord2(0d, 8d / 3d), new Coord2(0d, 4d / 3d), new Coord2(0d, 0d))
        ]);

        Assert.Equal(2, PathAlgorithms.IntersectsLine(path,
            (new Coord2(-1d, 2d), new Coord2(5d, 2d))).Count);
        Assert.True(PathAlgorithms.ContainsPoint(path, new Coord2(2d, 2d)));
        Assert.False(PathAlgorithms.ContainsPoint(path, new Coord2(6d, 2d)));
    }

    [Fact]
    public void ConcretePathExposesTraitDefaultsAndGenericFactoryVariants()
    {
        var path = TupleBezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
        [
            (new Coord2(1d, 0d), new Coord2(2d, 0d), new Coord2(3d, 0d)),
            (new Coord2(3d, 1d), new Coord2(3d, 2d), new Coord2(3d, 3d))
        ]);

        Assert.Equal(2, path.ToCurves().Length);
        Assert.Equal((new Coord2(0d, 0d), new Coord2(3d, 3d)), path.BoundingBox());
        Assert.Equal((new Coord2(0d, 0d), new Coord2(3d, 3d)), path.FastBoundingBox());
        Assert.Equal(new Bounds<Coord2>(new Coord2(0d, 0d), new Coord2(3d, 3d)),
            path.BoundingBox<Bounds<Coord2>>());
        Assert.Equal(new Bounds<Coord2>(new Coord2(0d, 0d), new Coord2(3d, 3d)),
            path.FastBoundingBox<Bounds<Coord2>>());

        var reversed = path.Reversed();
        Assert.Equal(new Coord2(3d, 3d), reversed.StartPoint);
        Assert.Equal((new Coord2(3d, 2d), new Coord2(3d, 1d), new Coord2(3d, 0d)), reversed.CubicSegments[0]);
        Assert.Equal((new Coord2(2d, 0d), new Coord2(1d, 0d), new Coord2(0d, 0d)), reversed.CubicSegments[1]);

        var translated = path.MapPoints(point => new Coord2(point.X + 10d, point.Y + 20d));
        Assert.Equal(new Coord2(10d, 20d), translated.StartPoint);
        Assert.Equal(new Coord2(13d, 23d), translated.CubicSegments[1].EndPoint);

        var offset = path.WithOffset(new Coord2(-2d, 5d));
        Assert.Equal(new Coord2(-2d, 5d), offset.StartPoint);
        Assert.Equal(new Coord2(1d, 8d), offset.CubicSegments[1].EndPoint);

        var reversedFactory = path.Reversed<BezierPath<Coord2>>();
        var mappedFactory = path.MapPoints<BezierPath<Coord2>>(point => point + new Coord2(1d, 1d));
        var offsetFactory = path.WithOffset<BezierPath<Coord2>>(new Coord2(2d, -1d));
        Assert.Equal(new Coord2(3d, 3d), reversedFactory.StartPoint);
        Assert.Equal(new Coord2(1d, 1d), mappedFactory.StartPoint);
        Assert.Equal(new Coord2(2d, -1d), offsetFactory.StartPoint);

        var fromCurves = TupleBezierPath<Coord2>.FromConnectedCurves(path.ToCurves());
        Assert.Equal(path.StartPoint, fromCurves.StartPoint);
        Assert.Equal(path.CubicSegments, fromCurves.CubicSegments);
    }

    [Fact]
    public void ThreeDimensionalTuplePathMatchesTheSimpleBezierPath3Shape()
    {
        var source = (StartPoint: new Coord3(0d, 0d, 0d),
            Segments: new List<(Coord3 Control1, Coord3 Control2, Coord3 EndPoint)>
            {
                (new(1d, 1d, 1d), new(2d, 2d, 2d), new(3d, 3d, 3d))
            });

        var path = TupleBezierPath<Coord3>.FromTuple(source);
        var roundTrip = path.ToTuple();
        var genericPath = TupleBezierPath<Coord3>.FromPath(path);
        var offset = path.WithOffset(new Coord3(-1d, 2d, 4d));
        var bounds = path.BoundingBox();

        Assert.Equal(source.StartPoint, roundTrip.StartPoint);
        Assert.Equal(source.Segments, roundTrip.Segments);
        Assert.Equal(source.StartPoint, genericPath.StartPoint);
        Assert.Equal(source.Segments, genericPath.CubicSegments);
        Assert.Equal(new Coord3(-1d, 2d, 4d), offset.StartPoint);
        Assert.Equal(new Coord3(2d, 5d, 7d), offset.CubicSegments[0].EndPoint);
        Assert.Equal((new Coord3(0d, 0d, 0d), new Coord3(3d, 3d, 3d)), bounds);
    }

    private static TPath CreateFromFactory<TPath, TPoint>(IBezierPath<TPoint> path)
        where TPoint : struct, FloCurves.Geometry.ICoordinate<TPoint>
        where TPath : IBezierPathFactory<TPath, TPoint>
        => TPath.FromPath(path);
}
