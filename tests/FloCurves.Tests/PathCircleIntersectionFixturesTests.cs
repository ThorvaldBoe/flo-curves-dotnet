using FloCurves;
using Path031 = FloCurves.V0_3_1.Bezier.Path;
using Circle031 = FloCurves.V0_3_1.Arc.Circle<FloCurves.Coord2>;
using Path080 = FloCurves.V0_8_0.Bezier.Path;
using Circle080 = FloCurves.V0_8_0.Arc.Circle<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class PathCircleIntersectionFixturesTests
{
    private readonly record struct GenericLine080(Coord2 Start, Coord2 End)
        : FloCurves.V0_8_0.Line.ILine<GenericLine080, Coord2>
    {
        public (Coord2 Start, Coord2 End) Points => (Start, End);
        public static GenericLine080 FromPoints(Coord2 startPoint, Coord2 endPoint) => new(startPoint, endPoint);
    }

    [Fact]
    public void Pinned031CircleLineIntersectionsMatchRustFixtures()
    {
        var center = new Coord2(5d, 5d);
        var circle = new Circle031(center, 4d).ToPath();
        CheckCircleLines(circle,
            Path031.PathAlgorithms.IntersectsLine,
            path => path.ToCurves(),
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void Pinned080CircleLineIntersectionsMatchRustFixtures()
    {
        var center = new Coord2(5d, 5d);
        var circle = new Circle080(center, 4d).ToPath();
        CheckCircleLines(circle,
            Path080.PathAlgorithms.IntersectsLine,
            path => path.ToCurves(),
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void Pinned031CirclePathIntersectionsMatchRustFixtures()
    {
        var first = new Circle031(new(5d, 5d), 4d).ToPath();
        var second = new Circle031(new(6d, 5.5d), 4d).ToPath();
        CheckCirclePaths(first, second,
            Path031.PathAlgorithms.IntersectsPath,
            path => path.ToCurves(),
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void Pinned080CirclePathIntersectionsMatchRustFixtures()
    {
        var first = new Circle080(new(5d, 5d), 4d).ToPath();
        var second = new Circle080(new(6d, 5.5d), 4d).ToPath();
        CheckCirclePaths(first, second,
            Path080.PathAlgorithms.IntersectsPath,
            path => path.ToCurves(),
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void Pinned031PathRayWrapperPreservesFiniteLineImplementation()
    {
        // The Rust API docs describe an unbounded ray, but the pinned path wrapper calls curve_intersects_line.
        var center = new Coord2(5d, 5d);
        var circle = new Circle031(center, 4d).ToPath();
        var longEndpoint = new Coord2(5d, 9.5d);
        var finiteHits = Path031.PathAlgorithms.IntersectsLine(circle, center, longEndpoint);
        var rayHits = Path031.PathAlgorithms.IntersectsRay(circle, center, longEndpoint);
        var line = new FloCurves.V0_3_1.Line.Line<Coord2>(center, longEndpoint);
        var lineHits = Path031.PathAlgorithms.IntersectsRay(circle, line);

        Assert.Single(finiteHits);
        Assert.Equal(finiteHits, rayHits);
        Assert.Equal(finiteHits, lineHits);
        Assert.Empty(Path031.PathAlgorithms.IntersectsRay(circle, center, new Coord2(5d, 8.9999d)));
        Assert.Empty(Path031.PathAlgorithms.IntersectsRay(circle, new FloCurves.V0_3_1.Line.Line<Coord2>(center, new Coord2(5d, 8.9999d))));
    }
    [Fact]
    public void Pinned080PathRayWrapperPreservesFiniteLineImplementation()
    {
        // The Rust API docs describe an unbounded ray, but the pinned path wrapper calls curve_intersects_line.
        var center = new Coord2(5d, 5d);
        var circle = new Circle080(center, 4d).ToPath();
        var longEndpoint = new Coord2(5d, 9.5d);
        var finiteHits = Path080.PathAlgorithms.IntersectsLine(circle, center, longEndpoint);
        var rayHits = Path080.PathAlgorithms.IntersectsRay(circle, center, longEndpoint);
        var line = new FloCurves.V0_8_0.Line.Line<Coord2>(center, longEndpoint);
        var lineHits = Path080.PathAlgorithms.IntersectsRay(circle, line);

        Assert.Single(finiteHits);
        Assert.Equal(finiteHits, rayHits);
        Assert.Equal(finiteHits, lineHits);
        Assert.Equal(finiteHits, lineHits);
        Assert.Empty(Path080.PathAlgorithms.IntersectsRay(circle, center, new Coord2(5d, 8.9999d)));
        Assert.Empty(Path080.PathAlgorithms.IntersectsRay(circle, new FloCurves.V0_8_0.Line.Line<Coord2>(center, new Coord2(5d, 8.9999d))));
    }

    [Fact]
    public void Pinned080PathLineIntersectionAcceptsGenericLineImplementations()
    {
        var center = new Coord2(5d, 5d);
        var circle = new Circle080(center, 4d).ToPath();
        var line = new GenericLine080(center, new Coord2(5d, 9.5d));

        var endpointHits = Path080.PathAlgorithms.IntersectsLine(circle, center, line.End);
        var genericLineHits = Path080.PathAlgorithms.IntersectsLine(circle, line);

        Assert.Single(genericLineHits);
        Assert.Equal(endpointHits, genericLineHits);
    }

    private static void CheckCircleLines<TPath, TCurve>(
        TPath path,
        Func<TPath, Coord2, Coord2, IReadOnlyList<(nuint SegmentIndex, double CurveT, double LineT)>> intersect,
        Func<TPath, TCurve[]> toCurves,
        Func<TCurve, double, Coord2> evaluate)
    {
        var center = new Coord2(5d, 5d);
        var length = 4.01d;
        var curves = toCurves(path);

        foreach (var line in new[]
        {
            (center, new Coord2(5d, 9.5d)),
            (center, new Coord2(5d, 0.5d)),
            (center, new Coord2(4.999999999999999d, 9.5d))
        })
            Assert.Single(intersect(path, line.Item1, line.Item2));

        for (var angle = 0; angle <= 20; angle++)
        {
            var radians = 2d * Math.PI * angle / 20d;
            var expected = center + new Coord2(Math.Sin(radians) * 4d, Math.Cos(radians) * 4d);
            var target = center + new Coord2(Math.Sin(radians) * length, Math.Cos(radians) * length);
            var hit = Assert.Single(intersect(path, center, target));
            Assert.True(expected.DistanceTo(evaluate(curves[checked((int)hit.SegmentIndex)], hit.CurveT)) < 0.01d);

            var shortTarget = center + new Coord2(Math.Sin(radians) * 3.9999d, Math.Cos(radians) * 3.9999d);
            Assert.Empty(intersect(path, center, shortTarget));
        }
    }

    private static void CheckCirclePaths<TPath, TCurve>(
        TPath first,
        TPath second,
        Func<TPath, TPath, double,
            IReadOnlyList<((nuint SegmentIndex, double CurveT) First, (nuint SegmentIndex, double CurveT) Second)>> intersect,
        Func<TPath, TCurve[]> toCurves,
        Func<TCurve, double, Coord2> evaluate)
    {
        var hits = intersect(first, second, 0.5d);
        Assert.Equal(2, hits.Count);
        var firstCurves = toCurves(first);
        var secondCurves = toCurves(second);
        foreach (var hit in hits)
        {
            var firstPoint = evaluate(firstCurves[checked((int)hit.First.SegmentIndex)], hit.First.CurveT);
            var secondPoint = evaluate(secondCurves[checked((int)hit.Second.SegmentIndex)], hit.Second.CurveT);
            Assert.True(firstPoint.DistanceTo(secondPoint) < 0.5d);
        }
    }
}
