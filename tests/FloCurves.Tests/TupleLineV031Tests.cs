using FloCurves;
using FloCurves.Geometry;
using Coord2 = FloCurves.Coord2;
using Line031 = FloCurves.V0_3_1.Line;
using Path031 = FloCurves.V0_3_1.Bezier.Path;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class TupleLineV031Tests
{
    [Fact]
    public void TupleLineAdaptsAndConvertsToTheTupleRepresentation()
    {
        (Coord2 Start, Coord2 End) points = (new(0d, 0d), new(2d, 2d));
        Line031.TupleLine<Coord2> line = points;
        Line031.ILine<Line031.TupleLine<Coord2>, Coord2> contract = line;

        Assert.Equal(new Coord2(1d, 1d), Line031.TupleLineExtensions.PointAtPos(points, 0.5d));
        Assert.Equal(0.5d, Line031.TupleLineExtensions.PosForPoint(points, new Coord2(1d, 1d)));
        Assert.Equal(new Coord2(1d, 1d), contract.PointAtPos(0.5d));
        Assert.Equal(0d, contract.PosForPoint(new Coord2(0d, 2d)));
        Assert.Equal(points, (ValueTuple<Coord2, Coord2>)line);
        Assert.Equal(points, new Line031.TupleLine<Coord2>(points).Points);
    }

    [Fact]
    public void TupleLineAndCurveConversionSupportThreeDimensionalCoordinates()
    {
        var start = new TestCoord3(1d, 2d, 3d);
        var end = new TestCoord3(1d, 2d, 9d);
        var line = new Line031.TupleLine<TestCoord3>(start, end);

        Assert.Equal(0.5d, line.PosForPoint(new TestCoord3(1d, 2d, 6d)));
        Assert.Equal(new TestCoord3(1d, 2d, 6d), line.PointAtPos(0.5d));

        var curve = Line031.LineOperations.ToBezierCurve<
            FloCurves.V0_3_1.Bezier.Curve<TestCoord3>, Line031.TupleLine<TestCoord3>, TestCoord3>(line);
        Assert.Equal(start, curve.StartPoint);
        Assert.InRange(Math.Abs(curve.ControlPoints.Control1.Z - 4.9998d), 0d, 1e-14d);
        Assert.InRange(Math.Abs(curve.ControlPoints.Control2.Z - 6.9996d), 0d, 1e-14d);
        Assert.Equal(1d, curve.ControlPoints.Control1.X);
        Assert.Equal(2d, curve.ControlPoints.Control1.Y);
        Assert.Equal(1d, curve.ControlPoints.Control2.X);
        Assert.Equal(2d, curve.ControlPoints.Control2.Y);
        Assert.Equal(end, curve.EndPoint);
    }

    [Fact]
    public void ConcreteLinePosForPointUsesEveryCoordinateComponent()
    {
        var start = new Extended2DCoord(1d, 2d, 3d);
        var end = new Extended2DCoord(1d, 2d, 9d);
        var line = new Line031.Line<Extended2DCoord>(start, end);

        Assert.Equal(0.5d, line.PosForPoint(new Extended2DCoord(1d, 2d, 6d)));
    }
    [Fact]
    public void TupleLineSupportsTwoDimensionalOperationsAndConversion()
    {
        (Coord2 Start, Coord2 End) horizontal = (new(-2d, 5d), new(12d, 5d));
        var line = new Line031.Line<Coord2>(horizontal.Start, horizontal.End);
        Assert.Equal(line.Coefficients(), Line031.Line2DExtensions.Coefficients(horizontal));
        Assert.Equal(line.UnnormalizedCoefficients(), Line031.Line2DExtensions.UnnormalizedCoefficients(horizontal));
        Assert.Equal(line.Coefficients(), Line031.LineOperations.Coefficients(horizontal.Start, horizontal.End));
        Assert.Equal(line.UnnormalizedCoefficients(), Line031.LineOperations.UnnormalizedCoefficients(horizontal.Start, horizontal.End));
        Assert.Equal(line.DistanceTo(new Coord2(4d, 3d)), Line031.Line2DExtensions.DistanceTo(horizontal, new Coord2(4d, 3d)));
        Assert.Equal(line.WhichSide(new Coord2(4d, 3d)), Line031.Line2DExtensions.WhichSide(horizontal, new Coord2(4d, 3d)));

        Assert.True(Line031.LineOperations.TryLineIntersection<Coord2>(
            (new(0d, 0d), new(2d, 2d)), (new(0d, 2d), new(2d, 0d)), out var hit));
        Assert.Equal(new Coord2(1d, 1d), hit);

        Assert.True(Line031.LineOperations.TryClipToBounds<Coord2>(horizontal,
            new Coord2(0d, 0d), new Coord2(10d, 10d), out var clipped));
        Assert.Equal(new Coord2(0d, 5d), clipped.Start);
        Assert.Equal(new Coord2(10d, 5d), clipped.End);

        var curve = Line031.LineOperations.ToBezierCurve<Curve031, Coord2>(horizontal);
        Assert.Equal(horizontal.Start, curve.StartPoint);
        Assert.Equal(horizontal.End, curve.EndPoint);
        var genericCurve = Line031.LineOperations.ToBezierCurve<Curve031, Line031.TupleLine<Coord2>, Coord2>(
            new Line031.TupleLine<Coord2>(horizontal));
        Assert.Equal(curve, genericCurve);
    }

    [Fact]
    public void TupleLinesWorkWithPathAndGraphQueries()
    {
        var path = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(4d, 0d)).LineTo(new(4d, 4d)).LineTo(new(0d, 4d)).LineTo(new(0d, 0d)).Build();
        var query = (Start: new Coord2(-1d, 2d), End: new Coord2(5d, 2d));

        Assert.Equal(2, Path031.PathAlgorithms.IntersectsLine(path, query).Count);
        Assert.Equal(2, Path031.PathAlgorithms.IntersectsRay(path, query).Count);

        var graph = Path031.GraphPath<Coord2, int>.FromPath(path, 1);
        Assert.Equal(2, graph.RayCollisions(query).Count);
    }

    private readonly record struct TestCoord3(double X, double Y, double Z) : IVectorCoordinate3D<TestCoord3>
    {
        public static nuint ComponentCount => 3;
        public static TestCoord3 Origin => new(0d, 0d, 0d);
        public static TestCoord3 FromComponents(ReadOnlySpan<double> components)
            => new(components[0], components[1], components[2]);
        public static TestCoord3 FromBiggestComponents(TestCoord3 first, TestCoord3 second)
            => new(Math.Max(first.X, second.X), Math.Max(first.Y, second.Y), Math.Max(first.Z, second.Z));
        public static TestCoord3 FromSmallestComponents(TestCoord3 first, TestCoord3 second)
            => new(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y), Math.Min(first.Z, second.Z));
        public double GetComponent(nuint index) => index switch
        {
            0 => X,
            1 => Y,
            2 => Z,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        public static TestCoord3 operator +(TestCoord3 first, TestCoord3 second)
            => new(first.X + second.X, first.Y + second.Y, first.Z + second.Z);
        public static TestCoord3 operator -(TestCoord3 first, TestCoord3 second)
            => new(first.X - second.X, first.Y - second.Y, first.Z - second.Z);
        public static TestCoord3 operator *(TestCoord3 point, double scale)
            => new(point.X * scale, point.Y * scale, point.Z * scale);
    }
    private readonly record struct Extended2DCoord(double X, double Y, double Z) : IVectorCoordinate2D<Extended2DCoord>
    {
        public static nuint ComponentCount => 3;
        public static Extended2DCoord Origin => new(0d, 0d, 0d);
        public static Extended2DCoord FromComponents(ReadOnlySpan<double> components)
            => new(components[0], components[1], components.Length > 2 ? components[2] : 0d);
        public static Extended2DCoord FromBiggestComponents(Extended2DCoord first, Extended2DCoord second)
            => new(Math.Max(first.X, second.X), Math.Max(first.Y, second.Y), Math.Max(first.Z, second.Z));
        public static Extended2DCoord FromSmallestComponents(Extended2DCoord first, Extended2DCoord second)
            => new(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y), Math.Min(first.Z, second.Z));
        public double GetComponent(nuint index) => index switch
        {
            0 => X,
            1 => Y,
            2 => Z,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        public static Extended2DCoord operator +(Extended2DCoord first, Extended2DCoord second)
            => new(first.X + second.X, first.Y + second.Y, first.Z + second.Z);
        public static Extended2DCoord operator -(Extended2DCoord first, Extended2DCoord second)
            => new(first.X - second.X, first.Y - second.Y, first.Z - second.Z);
        public static Extended2DCoord operator *(Extended2DCoord point, double scale)
            => new(point.X * scale, point.Y * scale, point.Z * scale);
    }}
