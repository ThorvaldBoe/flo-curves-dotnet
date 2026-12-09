using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class BasisHelpersV080Tests
{
    [Fact]
    public void ScalarBasisAndDeCasteljau4MatchPinnedEndpointAndSamplingAssertions()
    {
        const double w1 = 2d, w2 = 3d, w3 = 4d, w4 = 5d;
        Assert.Equal(w1, BezierAlgorithms.Basis(0d, w1, w2, w3, w4));
        Assert.Equal(w4, BezierAlgorithms.Basis(1d, w1, w2, w3, w4));

        for (var index = 0; index < 100; index++)
        {
            var t = index / 100d;
            var basis = BezierAlgorithms.Basis(t, w1, w2, w3, w4);
            var deCasteljau = BezierAlgorithms.DeCasteljau4(t, w1, w2, w3, w4);
            Assert.InRange(Math.Abs(basis - deCasteljau), 0d, 1e-12d);
        }
    }

    [Fact]
    public void ScalarDeCasteljau2And3MatchTheGenericCoordinateOverloads()
    {
        var scalar2 = BezierAlgorithms.DeCasteljau2(0.37d, 1.2d, -3.4d);
        var point2 = BezierAlgorithms.DeCasteljau2(0.37d, new Coord2(1.2d, 0d), new Coord2(-3.4d, 0d));
        var scalar3 = BezierAlgorithms.DeCasteljau3(0.37d, 1.2d, -3.4d, 5.6d);
        var point3 = BezierAlgorithms.DeCasteljau3(0.37d,
            new Coord2(1.2d, 0d), new Coord2(-3.4d, 0d), new Coord2(5.6d, 0d));

        Assert.Equal(point2.X, scalar2, precision: 14);
        Assert.Equal(point3.X, scalar3, precision: 14);
    }
}
