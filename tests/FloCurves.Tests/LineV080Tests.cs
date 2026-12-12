using FloCurves;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class LineV080Tests
{
    [Fact]
    public void HorizontalAndVerticalPointParametersMatchRustFixtures()
    {
        var horizontal = new FloCurves.V0_8_0.Line.Line<Coord2>(new(2d, 3d), new(6d, 3d));
        var vertical = new FloCurves.V0_8_0.Line.Line<Coord2>(new(3d, 2d), new(3d, 6d));

        // Mirrors tests/line/coefficients.rs::pos_for_point_horizontal/vertical.
        Assert.Equal(0.5d, horizontal.PosForPoint(new Coord2(4d, 3d)), 3);
        Assert.Equal(0.5d, vertical.PosForPoint(new Coord2(3d, 4d)), 3);
    }

    [Fact]
    public void ConcreteLinePointParameterChecksEveryCoordinateComponent()
    {
        var line = new FloCurves.V0_8_0.Line.Line<Extended2DCoord>(
            new Extended2DCoord(0d, 0d, 0d), new Extended2DCoord(0d, 0d, 1d));

        Assert.Equal(0.5d, line.PosForPoint(new Extended2DCoord(0d, 0d, 0.5d)));
    }

    [Fact]
    public void CoefficientsProjectPointsAndReportDistance()
    {
        var line = new FloCurves.V0_8_0.Line.Line<Coord2>(new(0d, 0d), new(10d, 0d));
        var coeff = line.Coefficients();
        (double A, double B, double C) tuple = coeff;
        Assert.Equal((coeff.A, coeff.B, coeff.C), tuple);
        Assert.Equal(tuple, coeff.ToTuple());
        Assert.Equal(coeff.A, coeff.Item1);
        Assert.Equal(coeff.B, coeff.Item2);
        Assert.Equal(coeff.C, coeff.Item3);
        var tupleFields = coeff;
        tupleFields.Item2 = 17d;
        Assert.Equal(17d, tupleFields.B);
        Assert.Equal(0d, coeff.DistanceTo(new Coord2(4d, 0d)), 10);
        Assert.Equal(3d, coeff.DistanceTo(new Coord2(4d, 3d)), 10);
        Assert.Equal(new Coord2(4d, 0d), coeff.NearestPoint(new Coord2(4d, 3d)));
        Assert.Equal(0.4d, line.PosForPoint(new Coord2(4d, 3d)), 10);
        Assert.True(double.IsPositiveInfinity(coeff.XForY(3d)));
        Assert.Equal(0d, coeff.YForX(4d));

        var zeroNormal = new FloCurves.V0_8_0.Line.LineCoefficients(0d, 0d, 1d);
        Assert.False(zeroNormal.IsPoint);
        Assert.Equal(1d, zeroNormal.DistanceTo(new Coord2(4d, 3d)));
        Assert.True(new FloCurves.V0_8_0.Line.LineCoefficients(0d, 0d, 0d).IsPoint);
    }

    [Fact]
    public void HorizontalAndVerticalLinesKeepSignedDistanceOnBothSides()
    {
        // Port of line/coefficients.rs::distance_from_horizontal_line and distance_from_vertical_line.
        var horizontal = new FloCurves.V0_8_0.Line.Line<Coord2>(new(2d, 3d), new(8d, 3d));
        Assert.True(Math.Abs(horizontal.DistanceTo(new Coord2(4d, 3d))) < 0.001d);
        Assert.True(Math.Abs(horizontal.DistanceTo(new Coord2(5d, 4d)) - 1d) < 0.001d);
        Assert.True(Math.Abs(horizontal.DistanceTo(new Coord2(3d, 0d)) + 3d) < 0.001d);

        var vertical = new FloCurves.V0_8_0.Line.Line<Coord2>(new(2d, 3d), new(2d, 9d));
        Assert.True(Math.Abs(vertical.DistanceTo(new Coord2(2d, 5d))) < 0.001d);
        Assert.True(Math.Abs(vertical.DistanceTo(new Coord2(3d, 4d)) - 1d) < 0.001d);
        Assert.True(Math.Abs(vertical.DistanceTo(new Coord2(0d, 0d)) + 2d) < 0.001d);
    }

    [Fact]
    public void DiagonalLineDistanceMatchesPinnedRustFixtures()
    {
        // Port of the pinned 0.8.0 tests/line/coefficients.rs::distance_from_diagonal_line.
        var line = new FloCurves.V0_8_0.Line.Line<Coord2>(new(2d, 3d), new(5d, 9d));
        Assert.True(Math.Abs(line.DistanceTo(new Coord2(3.5d, 6d))) < 0.001d);
        Assert.True(Math.Abs(line.DistanceTo(new Coord2(3d, 4d)) - 0.4472d) < 0.001d);
    }

    [Fact]
    public void LineIntersectionAndRectangleClippingRespectBounds()
    {
        Assert.True(FloCurves.V0_8_0.Line.LineOperations.TryLineIntersection(
            new Coord2(0d, 0d), new Coord2(4d, 4d), new Coord2(0d, 4d), new Coord2(4d, 0d), out var hit));
        Assert.Equal(new Coord2(2d, 2d), hit);
        Assert.False(FloCurves.V0_8_0.Line.LineOperations.TryLineIntersection(
            new Coord2(0d, 0d), new Coord2(1d, 0d), new Coord2(2d, -1d), new Coord2(2d, 1d), out _));
        Assert.True(FloCurves.V0_8_0.Line.LineOperations.TryClipToBounds(
            new Coord2(-1d, 2d), new Coord2(5d, 2d), new Coord2(0d, 0d), new Coord2(4d, 4d), out var clipped));
        Assert.Equal(new Coord2(0d, 2d), clipped.Start);
        Assert.Equal(new Coord2(4d, 2d), clipped.End);
    }

    [Fact]
    public void SourceOriginCrossingAndHorizontalClippingInputsMatchRust()
    {
        Assert.True(FloCurves.V0_8_0.Line.LineOperations.TryLineIntersection(
            new Coord2(-1d, 0d), new Coord2(1d, 0d),
            new Coord2(0d, 1d), new Coord2(0d, -1d), out var intersection));
        Assert.True(intersection.DistanceTo(new Coord2(0d, 0d)) < 0.01d);

        Assert.True(FloCurves.V0_8_0.Line.LineOperations.TryClipToBounds(
            new Coord2(-10d, 4d), new Coord2(20d, 4d),
            new Coord2(1d, 1d), new Coord2(10d, 10d), out var clipped));
        Assert.True(clipped.Start.DistanceTo(new Coord2(1d, 4d)) < 0.01d);
        Assert.True(clipped.End.DistanceTo(new Coord2(10d, 4d)) < 0.01d);
    }

    [Fact]
    public void RectangleClippingMatchesRustFloatBoundsWhenOneEndpointIsNaN()
    {
        Assert.True(FloCurves.V0_8_0.Line.LineOperations.TryClipToBounds(
            new Coord2(0d, 2d), new Coord2(5d, 2d), new Coord2(double.NaN, 0d), new Coord2(4d, 4d), out var clipped));
        Assert.Equal(new Coord2(4d, 2d), clipped.Start);
        Assert.Equal(new Coord2(4d, 2d), clipped.End);
    }

    [Fact]
    public void SegmentConvertsToCubicWithExpectedControls()
    {
        var curve = new FloCurves.V0_8_0.Line.Line<Coord2>(new(10d, 20d), new(40d, 30d)).ToBezierCurve();
        Assert.Equal(new Coord2(10d, 20d), curve.StartPoint);
        Assert.Equal(new Coord2(40d, 30d), curve.EndPoint);
        Assert.InRange(curve.ControlPoints.Control1.DistanceTo(new Coord2(19.999d, 23.333d)), 0d, 0.00001d);
        Assert.InRange(curve.ControlPoints.Control2.DistanceTo(new Coord2(29.998d, 26.666d)), 0d, 0.00001d);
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
    }
}




