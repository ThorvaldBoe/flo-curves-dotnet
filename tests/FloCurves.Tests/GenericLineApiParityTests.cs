using FloCurves;
using FloCurves.V0_3_1.Line;
using FloCurves.V0_8_0.Line;
using LineOps031 = FloCurves.V0_3_1.Line.LineOperations;
using LineOps080 = FloCurves.V0_8_0.Line.LineOperations;

namespace FloCurves.Tests;

public class GenericLineApiParityTests
{
    private readonly record struct CustomLine031(Coord2 Start, Coord2 End)
        : FloCurves.V0_3_1.Line.ILine<CustomLine031, Coord2>
    {
        public (Coord2 Start, Coord2 End) Points => (Start, End);
        public static CustomLine031 FromPoints(Coord2 startPoint, Coord2 endPoint) => new(startPoint, endPoint);
    }

    private readonly record struct CustomLine080(Coord2 Start, Coord2 End)
        : FloCurves.V0_8_0.Line.ILine<CustomLine080, Coord2>
    {
        public (Coord2 Start, Coord2 End) Points => (Start, End);
        public static CustomLine080 FromPoints(Coord2 startPoint, Coord2 endPoint) => new(startPoint, endPoint);
    }

    [Fact]
    public void V031GenericLineDefaultsAndBlanketOperationsWorkForCustomImplementations()
    {
        var line = new CustomLine031(new(0d, 0d), new(2d, 2d));
        var contract = (FloCurves.V0_3_1.Line.ILine<CustomLine031, Coord2>)line;

        Assert.Equal(new Coord2(1d, 1d), contract.PointAtPos(0.5d));
        // 0.3.1 selects the first varying line component, even when its point delta is zero.
        Assert.Equal(0d, contract.PosForPoint(new Coord2(0d, 2d)));
        Assert.Equal(-Math.Sqrt(0.5d), FloCurves.V0_3_1.Line.Line2DExtensions.DistanceTo(line, new Coord2(0d, 1d)), 12);
        Assert.True(LineOps031.TryLineIntersection<CustomLine031, Coord2>(
            new(new(0d, 0d), new(2d, 0d)), new(new(1d, -1d), new(1d, 1d)), out var intersection));
        Assert.Equal(new Coord2(1d, 0d), intersection);

        var crossing = new CustomLine031(new(-2d, 5d), new(12d, 5d));
        Assert.True(LineOps031.TryClipToBounds<CustomLine031, Coord2>(crossing,
            new Coord2(0d, 0d), new Coord2(10d, 10d), out var clipped));
        Assert.Equal(new Coord2(0d, 5d), clipped.Start);
        Assert.Equal(new Coord2(10d, 5d), clipped.End);

        var curve = LineOps031.ToBezierCurve<FloCurves.V0_3_1.Bezier.Curve<Coord2>, CustomLine031, Coord2>(line);
        Assert.Equal(line.Start, curve.StartPoint);
        Assert.Equal(line.End, curve.EndPoint);
        Assert.Equal(line.Start + (line.End - line.Start) * 0.3333d, curve.ControlPoints.Control1);
    }

    [Fact]
    public void V080GenericLineDefaultsAndBlanketOperationsWorkForCustomImplementations()
    {
        var diagonal = new CustomLine080(new(0d, 0d), new(2d, 2d));
        var contract = (FloCurves.V0_8_0.Line.ILine<CustomLine080, Coord2>)diagonal;

        Assert.Equal(new Coord2(1d, 1d), contract.PointAtPos(0.5d));
        // 0.8.0 skips a varying component when the probe delta for it is zero.
        Assert.Equal(1d, contract.PosForPoint(new Coord2(0d, 2d)));
        Assert.Equal(-Math.Sqrt(0.5d), FloCurves.V0_8_0.Line.Line2DExtensions.DistanceTo(diagonal, new Coord2(0d, 1d)), 12);
        Assert.Equal(new Coord2(0.5d, 0.5d), FloCurves.V0_8_0.Line.Line2DExtensions.NearestPoint(diagonal, new Coord2(-1d, 2d)));
        Assert.Equal(Math.PI * 1.5d, FloCurves.V0_8_0.Line.Line2DExtensions.AngleTo(
            new CustomLine080(new(0d, 0d), new(1d, 0d)),
            new CustomLine080(new(0d, 0d), new(0d, 1d))), 12);

        Assert.True(LineOps080.TryLineIntersection<CustomLine080, Coord2>(
            new(new(0d, 0d), new(2d, 0d)), new(new(1d, -1d), new(1d, 1d)), out var intersection));
        Assert.Equal(new Coord2(1d, 0d), intersection);

        var crossing = new CustomLine080(new(-2d, 5d), new(12d, 5d));
        Assert.True(LineOps080.TryClipToBounds<CustomLine080, Coord2>(crossing,
            new Coord2(0d, 0d), new Coord2(10d, 10d), out var clipped));
        Assert.Equal(new Coord2(0d, 5d), clipped.Start);
        Assert.Equal(new Coord2(10d, 5d), clipped.End);

        var curve = LineOps080.ToBezierCurve<FloCurves.V0_8_0.Bezier.Curve<Coord2>, CustomLine080, Coord2>(diagonal);
        Assert.Equal(diagonal.Start, curve.StartPoint);
        Assert.Equal(diagonal.End, curve.EndPoint);
        Assert.Equal(diagonal.Start + (diagonal.End - diagonal.Start) * 0.3333d, curve.ControlPoints.Control1);
    }
}
