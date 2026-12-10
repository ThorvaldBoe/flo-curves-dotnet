using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class CurveDistortionV080Tests
{
    [Fact]
    public void DistortingStraightCurveIntoSineWavePreservesMappingWithinPinnedTolerance()
    {
        // Port of distort.rs::line_to_sine_wave; retain its distance-walk sampling as well as denser supplemental samples.
        var source = Curve<Coord2>.FromPoints(new(100d, 100d),
            (new Coord2(100d, 100d), new Coord2(400d, 100d)), new(400d, 100d));
        var output = CurveDistortion.DistortCurve(source,
            (point, _) => new Coord2(point.X, point.Y + Math.Sin(point.X * 20d)), 1d, 1d);
        Assert.NotNull(output);
        Assert.NotEmpty(output!);
        foreach (var curve in output!)
        for (var index = 0; index <= 100; index++)
        {
            var point = curve.PointAtPos(index / 100d);
            var expected = 100d + Math.Sin(point.X * 20d);
            Assert.InRange(Math.Abs(point.Y - expected), 0d, 4d);
        }

        foreach (var curve in output!)
        foreach (var section in CurveWalking.WalkCurveEvenly(curve, 1d, 0.1d))
        {
            var (tMin, tMax) = section.OriginalCurveTValues();
            var tMid = (tMin + tMax) / 2d;
            var point = section.PointAtPos(tMid);
            var expected = 100d + Math.Sin(point.X * 20d);
            Assert.InRange(Math.Abs(point.Y - expected), 0d, 4d);
        }
    }

    [Fact]
    public void DistortingPathMapsItsStartAndFitsEachOutputSegment()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d)).LineTo(new(10d, 0d)).Build();
        var output = CurveDistortion.DistortPath(path,
            (point, _, _) => new Coord2(point.X, point.Y + Math.Sin(point.X)), 0.25d, 0.05d);
        Assert.NotNull(output);
        Assert.NotEmpty(output!.Segments);
        Assert.InRange(output.StartPoint.DistanceTo(new Coord2(0d, 0d)), 0d, 0.001d);
        Assert.InRange(output.Segments[^1].EndPoint.DistanceTo(new Coord2(10d, Math.Sin(10d))), 0d, 0.01d);
    }

    [Fact]
    public void DistortingEachCubicInAPathMatchesPinnedRustCallbackAndGeometry()
    {
        var first = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new Coord2(2d, 2d), new Coord2(4d, 2d)), new Coord2(6d, 0d));
        var second = Curve<Coord2>.FromPoints(new(6d, 0d),
            (new Coord2(8d, -2d), new Coord2(10d, -2d)), new Coord2(12d, 0d));
        var path = BezierPathBuilder<Coord2>.Start(first.StartPoint)
            .CurveTo(first.ControlPoints, first.EndPoint)
            .CurveTo(second.ControlPoints, second.EndPoint)
            .Build();
        var callbackInputs = new List<(Curve<Coord2> Curve, double T)>();

        var output = CurveDistortion.DistortPath(path, (point, curve, t) =>
        {
            callbackInputs.Add((curve, t));
            var controlY = curve.ControlPoints.Control1.Y + curve.ControlPoints.Control2.Y;
            return new Coord2(point.X, point.Y + 0.1d * t * (1d - t) * controlY);
        }, 1d, 0.25d);

        Assert.NotNull(output);
        Assert.Equal(new Coord2(0d, 0d), output!.StartPoint);
        Assert.Equal(2, output.Segments.Count);
        Assert.Equal(19, callbackInputs.Count);
        Assert.All(callbackInputs.Take(10), input => Assert.Equal(first, input.Curve));
        Assert.All(callbackInputs.Skip(10), input => Assert.Equal(second, input.Curve));
        Assert.Equal(0d, callbackInputs[0].T);
        Assert.Equal(0d, callbackInputs[1].T);
        Assert.Equal(0d, callbackInputs[10].T);
        Assert.Equal(1d, callbackInputs[9].T);
        Assert.Equal(1d, callbackInputs[18].T);

        static void AssertNear(Coord2 actual, Coord2 expected, string context)
        {
            Assert.InRange(Math.Abs(actual.X - expected.X), 0d, 1e-9d);
            Assert.InRange(Math.Abs(actual.Y - expected.Y), 0d, 1e-9d);
        }

        AssertNear(output.Segments[0].Control1, new Coord2(2.07559093519810611d, 1.95278449571902013d), "first control 1");
        AssertNear(output.Segments[0].Control2, new Coord2(3.87905444926826259d, 2.21180965731872936d), "first control 2");
        AssertNear(output.Segments[0].EndPoint, new Coord2(6d, 0d), "first end");
        AssertNear(output.Segments[1].Control1, new Coord2(8.07559093519809856d, -1.95278449571901036d), "second control 1");
        AssertNear(output.Segments[1].Control2, new Coord2(9.87905444926827236d, -2.21180965731873869d), "second control 2");
        AssertNear(output.Segments[1].EndPoint, new Coord2(12d, 0d), "second end");
    }
    [Fact]
    public void DistortingEmptyPathReturnsNull()
    {
        var empty = BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<PathSegment<Coord2>>());
        Assert.Null(CurveDistortion.DistortPath(empty, (point, _, _) => point, 1d, 0.1d));
    }

    [Fact]
    public void GenericDistortionOverloadsHonorCurveAndPathFactories()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new Coord2(0d, 0d), new Coord2(10d, 0d)), new(10d, 0d));
        static Coord2 Lift(Coord2 point, double _) => new(point.X, point.Y + 1d);
        var builtInCurves = CurveDistortion.DistortCurve(curve, Lift, 0.25d, 0.05d);
        var genericCurves = CurveDistortion.DistortCurve<Curve<Coord2>, Curve<Coord2>, Coord2>(
            curve, Lift, 0.25d, 0.05d);

        Assert.NotNull(builtInCurves);
        Assert.NotNull(genericCurves);
        Assert.Equal(builtInCurves!.Select(item => (item.ControlPoints.Control1, item.ControlPoints.Control2, item.EndPoint)),
            genericCurves!.Select(item => (item.ControlPoints.Control1, item.ControlPoints.Control2, item.EndPoint)));

        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d)).LineTo(new(10d, 0d)).Build();
        var genericPath = CurveDistortion.DistortPath<TupleBezierPath<Coord2>, Coord2>(
            path, (point, _, _) => new Coord2(point.X, point.Y + 1d), 0.25d, 0.05d);
        Assert.True(genericPath.HasValue);
        Assert.Equal(new Coord2(0d, 1d), genericPath.Value.StartPoint);
        Assert.NotEmpty(genericPath.Value.Segments);
        Assert.InRange(genericPath.Value.Segments[^1].EndPoint.DistanceTo(new Coord2(10d, 1d)), 0d, 0.01d);

        var emptyPath = BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<PathSegment<Coord2>>());
        var noGenericPath = CurveDistortion.DistortPath<TupleBezierPath<Coord2>, Coord2>(
            emptyPath, (point, _, _) => point, 1d, 0.1d);
        Assert.False(noGenericPath.HasValue);
    }
}
