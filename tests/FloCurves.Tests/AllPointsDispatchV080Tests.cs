using FloCurves;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class AllPointsDispatchV080Tests
{
    [Fact]
    public void GenericFlatnessUsesAllPointsOverride()
    {
        var curve = LinearPropertiesWithAllPoints(new(0d, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, 0d),
            (new(0d, 0d), (new(3d, 6d), new(7d, 6d)), new(10d, 0d)));

        Assert.Equal(6d, Curve2DExtensions.Flatness<AllPointsOverrideCurve, Coord2>(curve));
    }

    [Fact]
    public void GenericTinyCurveCheckUsesAllPointsOverride()
    {
        var curve = LinearPropertiesWithAllPoints(new(0d, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, 0d),
            (Coord2.Origin, (Coord2.Origin, Coord2.Origin), Coord2.Origin));

        Assert.True(CurveGeometryExtensions.IsTiny<AllPointsOverrideCurve, Coord2>(curve));
    }

    [Fact]
    public void SubdivisionOffsetFindsExtremitiesFromAllPointsOverride()
    {
        var pointPositions = new List<double>();
        var curve = new AllPointsOverrideCurve(new(0d, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, 0d),
            (new(0d, 0d), (new(3d, 6d), new(7d, 6d)), new(10d, 0d)), pointPositions);
        var options = new SubdivisionOffsetOptions().WithInitialSubdivisions(0)
            .WithMinDistance(1000d).WithMaxDistance(10000d).WithMaxError(10000d);

        _ = CurveOffset.OffsetLmsSubdivisions<AllPointsOverrideCurve, Coord2>(curve, _ => 0d, _ => 0d, options);

        Assert.Contains(pointPositions, t => Math.Abs(t - 0.5d) < 1e-12d);
    }

    private static AllPointsOverrideCurve LinearPropertiesWithAllPoints(
        Coord2 start, (Coord2 Control1, Coord2 Control2) controls, Coord2 end,
        (Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End) allPoints)
        => new(start, controls, end, allPoints);

    private sealed class AllPointsOverrideCurve(
        Coord2 startPoint,
        (Coord2 Control1, Coord2 Control2) controlPoints,
        Coord2 endPoint,
        (Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End) allPoints,
        List<double>? pointPositions = null)
        : IBezierCurveFactory<AllPointsOverrideCurve, Coord2>
    {
        public Coord2 StartPoint { get; } = startPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; } = controlPoints;
        public Coord2 EndPoint { get; } = endPoint;

        public AllPointsOverrideCurve Clone()
            => new(StartPoint, ControlPoints, EndPoint, allPoints, pointPositions);

        public (Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End) AllPoints() => allPoints;

        public Coord2 PointAtPos(double t)
        {
            pointPositions?.Add(t);
            return StartPoint * (1d - t) + EndPoint * t;
        }

        public static AllPointsOverrideCurve FromPoints(
            Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(startPoint, controlPoints, endPoint, (startPoint, controlPoints, endPoint));
    }
}
