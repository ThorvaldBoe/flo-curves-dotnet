using FloCurves;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class ContourTracingV080Tests
{
    [Fact]
    public void SinglePixelProducesOneClosedMarchingSquaresLoop()
    {
        var contour = new BoolSampledContour(new ContourSize(3, 3), new[]
        {
            false, false, false,
            false, true, false,
            false, false, false
        });

        var loops = ContourTracing.TraceContoursFromSamples(contour);

        var loop = Assert.Single(loops);
        Assert.Equal(loop[0], loop[^1]);
        Assert.Equal(5, loop.Count);
    }

    [Fact]
    public void TraceContoursFromEdgesConsumesItsInputOnlyOnce()
    {
        var contour = new BoolSampledContour(new ContourSize(3, 3), new[]
        {
            false, false, false,
            false, true, false,
            false, false, false
        });
        var edgeCells = contour.EdgeCellIterator().ToArray();
        var enumerationCount = 0;

        IEnumerable<(ContourPosition Position, ContourCell Cell)> SinglePassEdges()
        {
            if (++enumerationCount > 1) throw new InvalidOperationException("The edge source may only be enumerated once.");
            foreach (var edge in edgeCells) yield return edge;
        }

        var loops = ContourTracing.TraceContoursFromEdges(SinglePassEdges(), contour.Size);

        Assert.Equal(1, enumerationCount);
        var loop = Assert.Single(loops);
        Assert.Equal(loop[0], loop[^1]);
    }

    [Fact]
    public void FilledBlockProducesAClosedLoopWithOnlyValidEncodedEdges()
    {
        var values = new bool[36];
        for (var y = 1; y < 5; y++)
        for (var x = 1; x < 5; x++) values[y * 6 + x] = true;
        var contour = new BoolSampledContour(new ContourSize(6, 6), values);

        var loops = ContourTracing.TraceContoursFromSamples(contour);

        var loop = Assert.Single(loops);
        Assert.Equal(loop[0], loop[^1]);
        Assert.All(loop, edge => Assert.InRange(edge.Value, (nuint)0, (nuint)(2 * 7 * 7 - 1)));
    }

    [Fact]
    public void TraceContoursFromEdgesPreservesEdgeIdsForWideNativeContourSizes()
    {
        var size = new ContourSize((nuint)2_147_483_648, 3);
        var edgeCells = new (ContourPosition Position, ContourCell Cell)[]
        {
            (new ContourPosition(0, 0), ContourCell.FromCorners(false, false, false, true)),
            (new ContourPosition(1, 0), ContourCell.FromCorners(false, false, true, false)),
            (new ContourPosition(0, 1), ContourCell.FromCorners(false, true, false, false)),
            (new ContourPosition(1, 1), ContourCell.FromCorners(true, false, false, false))
        };

        var loop = Assert.Single(ContourTracing.TraceContoursFromEdges(edgeCells, size));

        Assert.Equal(5, loop.Count);
        Assert.Equal(loop[0], loop[^1]);
        Assert.All(loop, edge =>
        {
            var (start, end) = edge.ToContourCoords(size);
            Assert.InRange(start.X, (nuint)0, (nuint)2);
            Assert.InRange(start.Y, (nuint)0, (nuint)2);
            Assert.InRange(end.X, (nuint)0, (nuint)2);
            Assert.InRange(end.Y, (nuint)0, (nuint)2);
        });
    }

    [Fact]
    public void DistanceFieldTracingInterpolatesCircleBoundaryAndFitsAPath()
    {
        var center = new Coord2(128d, 128d);
        var path = new Circle<Coord2>(center, 80d).ToPath();
        var field = FloCurves.V0_8_0.Rasterize.PathDistanceField<Coord2>.FromPath(
            new FloCurves.V0_8_0.Bezier.Path.IBezierPath<Coord2>[] { path }, new ContourSize(256, 256));

        var loops = ContourTracing.TraceContoursFromDistanceField<Coord2>(field);
        var loop = Assert.Single(loops);
        Assert.Equal(loop[0], loop[^1]);
        Assert.True(loop.Count > 200);
        foreach (var point in loop)
            Assert.InRange(Math.Abs(point.DistanceTo(center) - 80d), 0d, 2d);

        var fitted = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 2d);
        var fittedPath = Assert.Single(fitted);
        Assert.NotEmpty(fittedPath.Segments);
        foreach (var curve in fittedPath.ToCurves())
        for (var step = 0; step < 20; step++)
            Assert.InRange(Math.Abs(curve.PointAtPos(step / 20d).DistanceTo(center) - 80d), 0d, 3d);
    }

    [Fact]
    public void DistanceFieldTracingMatchesRustNanClampBehavior()
    {
        var field = new NonFiniteDistanceField(
            new BoolSampledContour(new ContourSize(3, 3), new[]
            {
                false, false, false,
                false, true, false,
                false, false, false
            }));

        var points = Assert.Single(ContourTracing.TraceContoursFromDistanceField<Coord2>(field));

        Assert.All(points, point => Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y)));
    }

    [Fact]
    public void MarchingSquaresSeparatesDiagonalComponentsAndPerimeterHoles()
    {
        var diagonal = new U8SampledContour(new(3, 3),
        [
            1, 0, 0,
            0, 1, 0,
            0, 0, 1
        ]);
        Assert.Equal(3, ContourTracing.TraceContoursFromSamples(diagonal).Count);

        var perimeter = new U8SampledContour(new(3, 3),
        [
            1, 1, 1,
            1, 0, 1,
            1, 1, 1
        ]);
        Assert.Equal(2, ContourTracing.TraceContoursFromSamples(perimeter).Count);

        var insetPerimeter = new U8SampledContour(new(5, 5),
        [
            0, 0, 0, 0, 0,
            0, 1, 1, 1, 0,
            0, 1, 0, 1, 0,
            0, 1, 1, 1, 0,
            0, 0, 0, 0, 0
        ]);
        Assert.Equal(2, ContourTracing.TraceContoursFromSamples(insetPerimeter).Count);
    }

    [Fact]
    public void MarchingSquaresTracesMultipleIsolatedAndFullyFilledRegions()
    {
        var isolated = new U8SampledContour(new(3, 3),
        [
            1, 0, 0,
            0, 0, 0,
            0, 0, 1
        ]);
        Assert.Equal(2, ContourTracing.TraceContoursFromSamples(isolated).Count);

        var filled = new U8SampledContour(new(3, 3), Enumerable.Repeat((byte)1, 9));
        Assert.Single(ContourTracing.TraceContoursFromSamples(filled));

        var insetFilled = new U8SampledContour(new(5, 5),
        [
            0, 0, 0, 0, 0,
            0, 1, 1, 1, 0,
            0, 1, 1, 1, 0,
            0, 1, 1, 1, 0,
            0, 0, 0, 0, 0
        ]);
        Assert.Single(ContourTracing.TraceContoursFromSamples(insetFilled));
    }

    [Fact]
    public void PinnedCircleContourEdgesLieOnInsideOutsideTransitions()
    {
        var contour = FilledCircle(80, 30d);
        var loop = Assert.Single(ContourTracing.TraceContoursFromSamples(contour));
        Assert.Equal(loop[0], loop[^1]);
        var transitionEdges = 0;

        foreach (var edge in loop)
        {
            var (start, end) = edge.ToContourCoords(contour.Size);
            var from = new ContourPosition(start.X - 1, start.Y - 1);
            var to = new ContourPosition(end.X - 1, end.Y - 1);
            if (contour.PointIsInside(from) != contour.PointIsInside(to)) transitionEdges++;
        }

        Assert.Equal(loop.Count, transitionEdges);
    }

    [Fact]
    public void PinnedCircleContourCoordinatesAndFittedPathStayWithinOneAndAHalfPixels()
    {
        const int size = 100;
        const double radius = 30d;
        var contour = FilledCircle(size, radius);
        var center = new Coord2(size / 2d + 1d, size / 2d + 1d);
        var edges = Assert.Single(ContourTracing.TraceContoursFromSamples(contour));
        Assert.Equal(edges[0], edges[^1]);
        foreach (var edge in edges)
            Assert.InRange(Math.Abs(edge.ToCoords(contour.Size).DistanceTo(center) - radius), 0d, 1.5d);

        var paths = ContourTracing.TracePathsFromSamples<Coord2>(contour, 1.5d);
        var path = Assert.Single(paths);
        var maximumError = path.ToCurves().SelectMany(curve => Enumerable.Range(0, 100)
            .Select(step => Math.Abs(curve.PointAtPos(step / 100d).DistanceTo(center) - radius))).Max();
        Assert.True(maximumError <= 1.5d, $"Maximum fitted-circle error {maximumError} exceeds 1.5.");
    }

    [Fact]
    public void PinnedSampledDistanceFieldTracingFitsTheCircleWithFewerThanTenCurves()
    {
        const int size = 100;
        const double radius = 30d;
        var center = size / 2d;
        var field = DistanceFieldFactory.CreateDistanceField((x, y) =>
            Math.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) - radius,
            new ContourSize(size, size));

        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);
        var path = Assert.Single(paths);
        var curves = path.ToCurves().ToArray();
        Assert.True(curves.Length < 10, $"Circle fit produced {curves.Length} curves.");
        var expectedCenter = new Coord2(center + 1d, center + 1d);
        var maximumError = curves.SelectMany(curve => Enumerable.Range(0, 100)
            .Select(step => Math.Abs(curve.PointAtPos(step / 100d).DistanceTo(expectedCenter) - radius))).Max();
        Assert.True(maximumError <= 0.2d, $"Maximum fitted-circle error {maximumError} exceeds 0.2.");
    }

    [Fact]
    public void PinnedChiselDistanceSamplesFitOneFinitePathWithFewerThanTwentySegments()
    {
        var field = SlowDistanceFieldFromPath(CreateChisel());
        var paths = ContourTracing.TracePathsFromSamples<Coord2>(field, 1d);
        var path = Assert.Single(paths);

        Assert.True(path.Segments.Count < 20);
        foreach (var curve in path.ToCurves())
        {
            Assert.True(double.IsFinite(curve.StartPoint.X) && double.IsFinite(curve.StartPoint.Y));
            Assert.True(double.IsFinite(curve.EndPoint.X) && double.IsFinite(curve.EndPoint.Y));
            var (control1, control2) = curve.ControlPoints;
            Assert.True(double.IsFinite(control1.X) && double.IsFinite(control1.Y));
            Assert.True(double.IsFinite(control2.X) && double.IsFinite(control2.Y));
        }
    }

    [Fact]
    public void PinnedChiselDistanceContourHasNoDegenerateOrLongPointSteps()
    {
        var field = SlowDistanceFieldFromPath(CreateChisel());
        var loops = ContourTracing.TraceContoursFromDistanceField<Coord2>(field);
        Assert.NotEmpty(loops);
        foreach (var loop in loops)
        for (var index = 1; index < loop.Count; index++)
        {
            var distance = loop[index - 1].DistanceTo(loop[index]);
            Assert.True(distance > 0.1d, $"Adjacent contour points are too close: {distance}.");
            Assert.True(distance < 2d, $"Adjacent contour points are too far apart: {distance}.");
        }
    }

    [Fact]
    public void PinnedChiselDistanceFieldTraceFitsOneFinitePathWithFewerThanTwentySegments()
    {
        var field = SlowDistanceFieldFromPath(CreateChisel());
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);
        var path = Assert.Single(paths);

        Assert.True(path.Segments.Count < 20);
        foreach (var curve in path.ToCurves())
        {
            Assert.True(double.IsFinite(curve.StartPoint.X) && double.IsFinite(curve.StartPoint.Y));
            Assert.True(double.IsFinite(curve.EndPoint.X) && double.IsFinite(curve.EndPoint.Y));
        }
    }

    private static F64SampledDistanceField SlowDistanceFieldFromPath(BezierPath<Coord2> path)
    {
        var (contour, offset) = PathContour<Coord2>.CenterPath([path], 4);
        var curves = path.ToCurves().ToArray();
        return DistanceFieldFactory.CreateDistanceField((x, y) =>
        {
            var position = new ContourPosition((int)x, (int)y);
            var point = new Coord2(x, y) + offset;
            var nearestDistance = curves.Min(curve =>
            {
                var t = BezierAlgorithms.NearestPointOnCurve(curve, point);
                return curve.PointAtPos(t).DistanceTo(point);
            });
            return ContourQueries.PointIsInside(contour, position) ? -nearestDistance : nearestDistance;
        }, contour.Size);
    }

    private static BezierPath<Coord2> CreateChisel()
        => BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(12d, 36d))
            .LineTo(new Coord2(36d, 48d))
            .LineTo(new Coord2(24d, 12d))
            .LineTo(new Coord2(0d, 0d))
            .Build();

    private static BoolSampledContour FilledCircle(int size, double radius)
    {
        var center = size / 2d;
        var samples = Enumerable.Range(0, size * size).Select(index =>
        {
            var x = index % size - center;
            var y = index / size - center;
            return x * x + y * y <= radius * radius;
        });
        return new BoolSampledContour(new ContourSize(size, size), samples);
    }

    private sealed class NonFiniteDistanceField(ISampledContour contour) : ISampledSignedDistanceField<ISampledContour>
    {
        public ContourSize FieldSize => contour.Size;
        public ISampledContour AsContour => contour;
        public double DistanceAtPoint(ContourPosition position)
            => position.X == 0 && position.Y == 0 ? double.NaN : 1d;
    }
}
