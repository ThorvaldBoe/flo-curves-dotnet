using FloCurves.Geometry;
using Path031 = FloCurves.V0_3_1.Bezier.Path;
using Path080 = FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests.Path;

public class PathBoundingBoxUnionDispatchTests
{
    [Fact]
    public void V031PathBoundsUseCallerSelectedUnionOperation()
    {
        var path = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(2d, 0d)).LineTo(new(4d, 2d)).Build();
        var tuplePath = Path031.TupleBezierPath<Coord2>.FromPath(path);
        Path031.IBezierPath<Coord2> interfacePath = path;

        AssertBoundsUnionCalls(() => path.BoundingBox<TrackingBounds>(), () => path.FastBoundingBox<TrackingBounds>());
        AssertBoundsUnionCalls(() => tuplePath.BoundingBox<TrackingBounds>(), () => tuplePath.FastBoundingBox<TrackingBounds>());
        AssertBoundsUnionCalls(() => interfacePath.BoundingBox<TrackingBounds>(), () => interfacePath.FastBoundingBox<TrackingBounds>());

        var emptyPath = Path031.BezierPathBuilder<Coord2>.Start(new(5d, 7d)).Build();
        AssertOriginBounds(emptyPath.BoundingBox<TrackingBounds>());
        AssertOriginBounds(emptyPath.FastBoundingBox<TrackingBounds>());
    }

    [Fact]
    public void V080PathBoundsUseCallerSelectedUnionOperation()
    {
        var path = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(2d, 0d)).LineTo(new(4d, 2d)).Build();
        var tuplePath = Path080.TupleBezierPath<Coord2>.FromPath(path);
        Path080.IBezierPath<Coord2> interfacePath = path;

        AssertBoundsUnionCalls(() => path.BoundingBox<TrackingBounds>(), () => path.FastBoundingBox<TrackingBounds>());
        AssertBoundsUnionCalls(() => tuplePath.BoundingBox<TrackingBounds>(), () => tuplePath.FastBoundingBox<TrackingBounds>());
        AssertBoundsUnionCalls(() => interfacePath.BoundingBox<TrackingBounds>(), () => interfacePath.FastBoundingBox<TrackingBounds>());

        var emptyPath = Path080.BezierPathBuilder<Coord2>.Start(new(5d, 7d)).Build();
        AssertOriginBounds(emptyPath.BoundingBox<TrackingBounds>());
        AssertOriginBounds(emptyPath.FastBoundingBox<TrackingBounds>());
    }

    private static void AssertBoundsUnionCalls(Func<TrackingBounds> boundingBox, Func<TrackingBounds> fastBoundingBox)
    {
        Assert.Equal(1, boundingBox().UnionCount);
        Assert.Equal(1, fastBoundingBox().UnionCount);
    }

    private static void AssertOriginBounds(TrackingBounds bounds)
    {
        Assert.Equal(Coord2.Origin, bounds.Min);
        Assert.Equal(Coord2.Origin, bounds.Max);
        Assert.Equal(0, bounds.UnionCount);
    }

    private readonly record struct TrackingBounds(Coord2 Min, Coord2 Max, int UnionCount)
        : IBoundingBox<TrackingBounds, Coord2>
    {
        public static TrackingBounds FromMinMax(Coord2 min, Coord2 max) => new(min, max, 0);

        public TrackingBounds UnionBounds(TrackingBounds target)
            => new(Coord2.FromSmallestComponents(Min, target.Min),
                Coord2.FromBiggestComponents(Max, target.Max), UnionCount + target.UnionCount + 1);
    }
}
