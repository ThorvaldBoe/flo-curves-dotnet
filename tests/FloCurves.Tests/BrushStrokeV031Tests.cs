using FloCurves.Supplemental.V0_3_1.Geometry;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;
using FloCurves.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public sealed class BrushStrokeV031Tests
{
    [Fact]
    public void CurveSamplingReturnsDaubsAndThePinnedSourceOffset()
    {
        var curve = Curve<Coord3>.FromPoints(
            new Coord3(10d, 20d, 2d),
            (new Coord3(13d, 20d, 3d), new Coord3(17d, 20d, 4d)),
            new Coord3(20d, 20d, 6d));

        var (daubs, offset) = BrushStroke.DaubsFromCurve(new CircularBrush(), curve, 2d, 0.25d);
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
    public void PathSamplingDropsTheDuplicateDaubAtLaterSegmentJoins()
    {
        var path = BezierPathBuilder<Coord3>.Start(new Coord3(10d, 20d, 2d))
            .LineTo(new Coord3(20d, 20d, 4d))
            .LineTo(new Coord3(30d, 20d, 6d))
            .Build();
        var brush = new CircularBrush();

        var (pathDaubs, offset) = BrushStroke.DaubsFromPath(brush, path, 2d, 0.25d);
        var individualCurveDaubs = path.ToCurves().SelectMany(curve =>
            BrushStroke.DaubsFromCurve(brush, curve, 2d, 0.25d).Daubs).ToArray();
        var samples = pathDaubs.ToArray();

        Assert.Equal(new Coord2(2d, 12d), offset);
        Assert.Equal(individualCurveDaubs.Length - 1, samples.Length);
    }

    [Fact]
    public void VariableRadiusCurvePipelineRestoresTheOriginalCoordinates()
    {
        var curve = Curve<Coord3>.FromPoints(
            new Coord3(100d, 100d, 5d),
            (new Coord3(110d, 100d, 5d), new Coord3(120d, 100d, 5d)),
            new Coord3(130d, 100d, 5d));
        var sourcePath = BezierPathBuilder<Coord3>.Start(curve.StartPoint)
            .CurveTo(curve.ControlPoints, curve.EndPoint)
            .Build();

        var paths = BrushStroke.FromCurve<Coord3, Coord2, CircularDistanceField>(
            new CircularBrush(), curve, 2d, 0.5d);
        var pathPaths = BrushStroke.FromPath<Coord3, Coord2, CircularDistanceField>(
            new CircularBrush(), sourcePath, 2d, 0.5d);
        var interceptPaths = BrushStroke.FromPathUsingIntercepts<Coord3, Coord2, CircularDistanceField>(
            new CircularBrush(), sourcePath, 2d, 0.5d);

        var path = Assert.Single(paths);
        Assert.NotEmpty(path.Segments);
        foreach (var traced in pathPaths.Concat(interceptPaths).Append(path))
        {
            var bounds = traced.BoundingBox();
            Assert.InRange(bounds.Min.X, 90d, 110d);
            Assert.InRange(bounds.Max.X, 120d, 140d);
            Assert.InRange(bounds.Min.Y, 90d, 110d);
            Assert.InRange(bounds.Max.Y, 90d, 110d);
        }
        Assert.Single(pathPaths);
        Assert.Single(interceptPaths);
    }
}
