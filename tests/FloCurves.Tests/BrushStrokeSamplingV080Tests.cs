using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class BrushStrokeSamplingV080Tests
{
    [Fact]
    public void CurveSamplingUsesProjectedBoundsAndInterpolatesRadiusAtWalkSectionMidpoints()
    {
        var curve = Curve<Coord3>.FromPoints(
            new Coord3(10d, 20d, 2d),
            (new Coord3(13d, 20d, 3d), new Coord3(17d, 20d, 4d)),
            new Coord3(20d, 20d, 6d));

        var (daubs, offset) = BrushStrokeSampling.DaubsFromCurve(new CircularBrush(), curve, 2d, 0.25d);
        var samples = daubs.ToArray();

        Assert.Equal(new Coord2(2d, 12d), offset);
        Assert.True(samples.Length > 1);
        Assert.All(samples, sample =>
        {
            Assert.True(sample.Daub.Radius > 0d);
            Assert.True(sample.Position.X >= 0 && sample.Position.Y >= 0);
        });
        Assert.Equal(samples.Length, samples.Select(sample => sample.Position).Distinct().Count());
    }

    [Fact]
    public void PathSamplingSkipsTheFirstDaubAtEachLaterSegmentJoin()
    {
        var path = BezierPathBuilder<Coord3>.Start(new Coord3(10d, 20d, 2d))
            .LineTo(new Coord3(20d, 20d, 4d))
            .LineTo(new Coord3(30d, 20d, 6d))
            .Build();
        var brush = new CircularBrush();

        var (pathDaubs, offset) = BrushStrokeSampling.DaubsFromPath(brush, path, 2d, 0.25d);
        var curveDaubs = path.ToCurves().SelectMany(curve =>
            BrushStrokeSampling.DaubsFromCurve(brush, curve, 2d, 0.25d).Daubs).ToArray();
        var samples = pathDaubs.ToArray();

        Assert.Equal(new Coord2(2d, 12d), offset);
        Assert.Equal(curveDaubs.Length - 1, samples.Length);
        Assert.All(samples, sample => Assert.True(sample.Position.X >= 0 && sample.Position.Y >= 0));
    }

    [Fact]
    public void NonpositiveRadiiAreSkippedAndEmptyPathsProduceNoDaubs()
    {
        var curve = Curve<Coord3>.FromPoints(
            new Coord3(10d, 20d, -1d),
            (new Coord3(13d, 20d, -2d), new Coord3(17d, 20d, -2d)),
            new Coord3(20d, 20d, -1d));
        var (curveDaubs, _) = BrushStrokeSampling.DaubsFromCurve(new CircularBrush(), curve, 2d, 0.25d);
        var emptyPath = BezierPathBuilder<Coord3>.Start(new Coord3(10d, 20d, 2d)).Build();
        var (pathDaubs, offset) = BrushStrokeSampling.DaubsFromPath(new CircularBrush(), emptyPath, 2d, 0.25d);

        Assert.Empty(curveDaubs);
        Assert.Empty(pathDaubs);
        Assert.Equal(new Coord2(-2d, -2d), offset);
    }

    [Fact]
    public void CurveAndPathBrushPipelinesReturnOneOffsetRestoredStroke()
    {
        var start = new Coord3(100d, 100d, 5d);
        var end = new Coord3(130d, 100d, 5d);
        var curve = Curve<Coord3>.FromPoints(start,
            (new Coord3(110d, 100d, 5d), new Coord3(120d, 100d, 5d)), end);
        var path = BezierPathBuilder<Coord3>.Start(start).LineTo(end).Build();
        var brush = new CircularBrush();

        var curvePaths = BrushStrokeSampling.TracePathsFromCurve<Coord3, Coord2, CircularDistanceField>(brush, curve, 2d, 0.5d);
        var pathPaths = BrushStrokeSampling.TracePathsFromPath<Coord3, Coord2, CircularDistanceField>(brush, path, 2d, 0.5d);
        var interceptPaths = BrushStrokeSampling.TracePathsFromPathUsingIntercepts<Coord3, Coord2, CircularDistanceField>(brush, path, 2d, 0.5d);

        Assert.Single(curvePaths);
        Assert.Single(pathPaths);
        Assert.Single(interceptPaths);
        foreach (var result in curvePaths.Concat(pathPaths).Concat(interceptPaths))
        {
            var bounds = result.BoundingBox();
            Assert.InRange(bounds.Min.X, 90d, 110d);
            Assert.InRange(bounds.Max.X, 129d, 140d);
            Assert.InRange(bounds.Min.Y, 90d, 103d);
            Assert.InRange(bounds.Max.Y, 97d, 110d);
        }
    }

    [Fact]
    public void CircularBrushPlacementTracesBackToItsRequestedCenter()
    {
        const double radius = 32.1d;
        var center = new Coord2(123.4d, 345.6d);
        var placement = new CircularBrush().CreateDaub(center.X, center.Y, radius)!.Value;
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([placement]);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);

        Assert.Single(paths);
        foreach (var curve in paths[0].ToCurves())
        for (var step = 0; step < 100; step++)
        {
            var point = curve.PointAtPos(step / 100d);
            Assert.InRange(Math.Abs(point.DistanceTo(center) - radius), 0d, 0.2d);
        }
    }
}
