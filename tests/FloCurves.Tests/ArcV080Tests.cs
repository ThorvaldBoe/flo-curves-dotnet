using FloCurves;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class ArcV0_8_0Tests
{
    [Fact]
    public void QuarterCircleArcHasTheExpectedEndpoints()
    {
        var arc = new FloCurves.V0_8_0.Arc.Circle<Coord2>(new(0d, 0d), 1d)
            .Arc(0d, Math.PI / 2d).ToBezierCurve();

        Assert.InRange(arc.StartPoint.DistanceTo(new Coord2(0d, 1d)), 0d, 0.01d);
        Assert.InRange(arc.EndPoint.DistanceTo(new Coord2(1d, 0d)), 0d, 0.01d);
    }

    [Fact]
    public void ZeroSweepArcPreservesThePinnedNonFiniteControlBehavior()
    {
        var center = new Coord2(4d, 3d);
        var curve = new FloCurves.V0_8_0.Arc.Circle<Coord2>(center, 3d)
            .Arc(0.7d, 0.7d).ToBezierCurve();

        Assert.InRange(curve.StartPoint.DistanceTo(curve.EndPoint), 0d, 1e-12d);
        Assert.True(double.IsNaN(curve.ControlPoints.Control1.X));
        Assert.True(double.IsNaN(curve.ControlPoints.Control1.Y));
        Assert.True(double.IsNaN(curve.ControlPoints.Control2.X));
        Assert.True(double.IsNaN(curve.ControlPoints.Control2.Y));
        Assert.True(double.IsNaN(curve.PointAtPos(0.5d).X));
    }

    [Theory]
    [InlineData(0d, 0d, 1d)]
    [InlineData(0d, 0d, 2d)]
    [InlineData(2d, 3d, 1d)]
    public void CircleCurvesStayNearTheRequestedRadius(double centerX, double centerY, double radius)
    {
        var center = new Coord2(centerX, centerY);
        var curves = new FloCurves.V0_8_0.Arc.Circle<Coord2>(center, radius).ToCurves();

        Assert.Equal(4, curves.Length);
        foreach (var curve in curves)
        for (var step = 0; step <= 10; step++)
        {
            var point = curve.PointAtPos(step / 10d);
            Assert.InRange(Math.Abs(point.DistanceTo(center) - radius), 0d, 0.01d);
        }
    }

    [Theory]
    [InlineData(0d, 0d)]
    [InlineData(-2d, 2d)]
    public void CircleCurvesPreserveUnvalidatedZeroAndNegativeRadii(double radius, double expectedDistance)
    {
        var center = new Coord2(4d, -3d);
        var curves = new FloCurves.V0_8_0.Arc.Circle<Coord2>(center, radius).ToCurves();

        Assert.Equal(4, curves.Length);
        foreach (var curve in curves)
        for (var step = 0; step <= 10; step++)
        {
            var point = curve.PointAtPos(step / 10d);
            Assert.InRange(Math.Abs(point.DistanceTo(center) - expectedDistance), 0d, 0.01d);
        }
    }

    [Fact]
    public void CircularArcSweepMatrixStaysNearTheRequestedRadius()
    {
        var center = new Coord2(4d, 3d);
        var circle = new FloCurves.V0_8_0.Arc.Circle<Coord2>(center, 3d);

        for (var startIndex = 0; startIndex < 10; startIndex++)
        {
            var startDegrees = startIndex * 9d;
            for (var endIndex = 1; endIndex < 10; endIndex++)
            {
                var endDegrees = startDegrees + endIndex * 9d;
                var curve = circle.Arc(startDegrees / 360d * 2d * Math.PI,
                    endDegrees / 360d * 2d * Math.PI).ToBezierCurve();
                for (var step = 0; step <= 10; step++)
                {
                    var point = curve.PointAtPos(step / 10d);
                    Assert.InRange(Math.Abs(point.DistanceTo(center) - 3d), 0d, 0.01d);
                }
            }
        }
    }

    [Fact]
    public void CirclePathContainsFourCircularSegments()
    {
        var center = new Coord2(5d, 5d);
        var path = new FloCurves.V0_8_0.Arc.Circle<Coord2>(center, 4d).ToPath();

        Assert.Equal(4, path.Segments.Count);
        foreach (var curve in path.ToCurves())
        for (var step = 0; step <= 10; step++)
        {
            var point = curve.PointAtPos(step / 10d);
            Assert.InRange(Math.Abs(point.DistanceTo(center) - 4d), 0d, 0.01d);
        }
    }

    [Fact]
    public void ArcConversionsHonorCallerSelectedCurveAndPathFactories()
    {
        var center = new Coord2(4d, 3d);
        var circle = new FloCurves.V0_8_0.Arc.Circle<Coord2>(center, 3d);
        var builtInCurves = circle.ToCurves();
        var customCurves = circle.ToCurves<FactoryCurve>();

        Assert.Equal(builtInCurves.Length, customCurves.Length);
        for (var index = 0; index < builtInCurves.Length; index++)
            AssertCurveEqual(builtInCurves[index], customCurves[index].Value);

        var arc = circle.Arc(0.2d, 1.1d);
        AssertCurveEqual(arc.ToBezierCurve(), arc.ToBezierCurve<FactoryCurve>().Value);

        var builtInPath = circle.ToPath();
        var customPath = circle.ToPath<RecordingPath>();
        Assert.Equal(builtInPath.StartPoint, customPath.StartPoint);
        Assert.Equal(builtInPath.Segments, customPath.Segments);
    }

    private static void AssertCurveEqual(Curve<Coord2> expected, Curve<Coord2> actual)
    {
        Assert.Equal(expected.StartPoint, actual.StartPoint);
        Assert.Equal(expected.ControlPoints, actual.ControlPoints);
        Assert.Equal(expected.EndPoint, actual.EndPoint);
    }

    private readonly struct FactoryCurve : IBezierCurveFactory<FactoryCurve, Coord2>
    {
        private FactoryCurve(Curve<Coord2> value) => Value = value;

        public Curve<Coord2> Value { get; }
        public Coord2 StartPoint => Value.StartPoint;
        public Coord2 EndPoint => Value.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => Value.ControlPoints;
        public FactoryCurve Clone() => this;

        public static FactoryCurve FromPoints(Coord2 startPoint,
            (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(Curve<Coord2>.FromPoints(startPoint, controlPoints, endPoint));
    }

    private sealed class RecordingPath : IBezierPathFactory<RecordingPath, Coord2>
    {
        private readonly BezierPath<Coord2> path;

        private RecordingPath(BezierPath<Coord2> path) => this.path = path;

        public Coord2 StartPoint => path.StartPoint;
        public IReadOnlyList<PathSegment<Coord2>> Segments => path.Segments;
        public IEnumerable<PathSegment<Coord2>> GetSegments() => path.GetSegments();
        public RecordingPath Clone() => new(path.Clone());

        public static RecordingPath FromPoints(Coord2 startPoint, IEnumerable<PathSegment<Coord2>> segments)
            => new(BezierPath<Coord2>.FromPoints(startPoint, segments));
    }
}
