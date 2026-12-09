using FloCurves;
using FloCurves.Geometry;
using Curve = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Deformation = FloCurves.V0_3_1.Bezier.CurveDeformation;

namespace FloCurves.Tests;

public class DeformV0_3_1Tests
{
    [Fact]
    public void MovingStraightLineMidpointUpwardPreservesEndpoints()
    {
        var curve = Curve.FromPoints(new(0d, 0d), (new Coord2(2.5d, 0d), new Coord2(7.5d, 0d)), new(10d, 0d));
        var changed = Deformation.MovePoint(curve, 0.5d, new Coord2(0d, 4d));
        var displacement = changed.PointAtPos(0.5d) - curve.PointAtPos(0.5d);

        Assert.InRange(Math.Abs(displacement.X), 0d, 0.01d);
        Assert.InRange(Math.Abs(displacement.Y - 4d), 0d, 0.01d);
        Assert.InRange(curve.StartPoint.DistanceTo(changed.StartPoint), 0d, 0.01d);
        Assert.InRange(curve.EndPoint.DistanceTo(changed.EndPoint), 0d, 0.01d);
    }

    [Fact]
    public void MovingMidpointPreservesEndpointsAndAppliesRequestedOffset()
    {
        var curve = Curve.FromPoints(new(10d, 20d), (new Coord2(0d, 15d), new Coord2(16d, 30d)), new(20d, 15d));
        var changed = Deformation.MovePoint(curve, 0.5d, new Coord2(3d, 4d));
        var displacement = changed.PointAtPos(0.5d) - curve.PointAtPos(0.5d);
        Assert.InRange(displacement.DistanceTo(new Coord2(3d, 4d)), 0d, 0.01d);
        Assert.InRange(curve.StartPoint.DistanceTo(changed.StartPoint), 0d, 0.01d);
        Assert.InRange(curve.EndPoint.DistanceTo(changed.EndPoint), 0d, 0.01d);
    }

    [Fact]
    public void MovingInteriorPointsAcrossParameterRangePreservesEachRequestedOffset()
    {
        var curve = Curve.FromPoints(new(5d, 23d), (new Coord2(-10d, 15d), new Coord2(26d, 30d)), new(22d, 17d));
        for (var index = 0; index < 100; index++)
        {
            var t = 0.9d * (index / 100d) + 0.05d;
            var changed = Deformation.MovePoint(curve, t, new Coord2(6d, -4d));
            var displacement = changed.PointAtPos(t) - curve.PointAtPos(t);
            Assert.InRange(displacement.DistanceTo(new Coord2(6d, -4d)), 0d, 0.01d);
            Assert.InRange(curve.StartPoint.DistanceTo(changed.StartPoint), 0d, 0.01d);
            Assert.InRange(curve.EndPoint.DistanceTo(changed.EndPoint), 0d, 0.01d);
        }
    }

    [Fact]
    public void DeformationWorksForAnInteriorParameterOtherThanOneHalf()
    {
        const double t = 0.32d;
        var curve = Curve.FromPoints(new(10d, 20d), (new Coord2(0d, 15d), new Coord2(16d, 30d)), new(20d, 15d));
        var changed = Deformation.MovePoint(curve, t, new Coord2(3d, 4d));
        Assert.InRange((changed.PointAtPos(t) - curve.PointAtPos(t)).DistanceTo(new Coord2(3d, 4d)), 0d, 0.01d);
    }
    [Fact]
    public void GenericMovePointUsesTheCallerSelectedOutputFactory()
    {
        const double t = 0.32d;
        var curve = Curve.FromPoints(new(10d, 20d), (new Coord2(0d, 15d), new Coord2(16d, 30d)), new(20d, 15d));
        var changed = Deformation.MovePoint<Curve, FactoryCurve, Coord2>(curve, t, new Coord2(3d, 4d));
        var movedPoint = ((FloCurves.V0_3_1.Bezier.IBezierCurve<FactoryCurve, Coord2>)changed).PointAtPos(t);
        var displacement = movedPoint - curve.PointAtPos(t);

        Assert.InRange(displacement.DistanceTo(new Coord2(3d, 4d)), 0d, 0.01d);
        Assert.InRange(changed.StartPoint.DistanceTo(curve.StartPoint), 0d, 0.01d);
        Assert.InRange(changed.EndPoint.DistanceTo(curve.EndPoint), 0d, 0.01d);
    }

    private readonly struct FactoryCurve : FloCurves.V0_3_1.Bezier.IBezierCurveFactory<FactoryCurve, Coord2>
    {
        public Coord2 StartPoint { get; }
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; }
        public Coord2 EndPoint { get; }

        private FactoryCurve(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

        public FactoryCurve Clone() => this;

        public static FactoryCurve FromPoints(
            Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(startPoint, controlPoints, endPoint);
    }
}
