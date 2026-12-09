using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class SubdivideV080Tests
{
    [Fact]
    public void DirectScalarSubdivide4MatchesPinnedLeftAndRightParameterRanges()
    {
        const double split = 0.33d;
        const double w1 = 1d, w2 = 2d, w3 = 3d, w4 = 4d;
        var (left, right) = BezierAlgorithms.Subdivide4(split, w1, w2, w3, w4);

        for (var index = 0; index < 100; index++)
        {
            var t = index / 100d;
            var originalLeft = BezierAlgorithms.Basis(t * split, w1, w2, w3, w4);
            var subdividedLeft = BezierAlgorithms.Basis(t, left.Start, left.Control1, left.Control2, left.End);
            var originalRight = BezierAlgorithms.Basis(split + t * (1d - split), w1, w2, w3, w4);
            var subdividedRight = BezierAlgorithms.Basis(t, right.Start, right.Control1, right.Control2, right.End);

            Assert.InRange(Math.Abs(originalLeft - subdividedLeft), 0d, 1e-12d);
            Assert.InRange(Math.Abs(originalRight - subdividedRight), 0d, 1e-12d);
        }
    }

    [Fact]
    public void GenericPointSubdivide4MatchesTheScalarControlPolygons()
    {
        const double split = 0.33d;
        var scalar = BezierAlgorithms.Subdivide4(split, 1d, 2d, 3d, 4d);
        var point = BezierAlgorithms.Subdivide4(split,
            new Coord2(1d, 0d), new Coord2(2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d));

        Assert.Equal(
            (new Coord2(scalar.Left.Start, 0d), new Coord2(scalar.Left.Control1, 0d),
                new Coord2(scalar.Left.Control2, 0d), new Coord2(scalar.Left.End, 0d)),
            point.Left);
        Assert.Equal(
            (new Coord2(scalar.Right.Start, 0d), new Coord2(scalar.Right.Control1, 0d),
                new Coord2(scalar.Right.Control2, 0d), new Coord2(scalar.Right.End, 0d)),
            point.Right);
    }
}
