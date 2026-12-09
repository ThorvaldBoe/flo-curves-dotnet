using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveSearchV080Tests
{
    [Fact]
    public void FindsTheParameterForAnXCoordinate()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, 1d, -2d, 3d, 4d, (min, max) => min < 1.5d && max > 1.5d);
        Assert.Single(values);
        Assert.InRange(Math.Abs(BezierAlgorithms.Basis(values[0], 1d, -2d, 3d, 4d) - 1.5d), 0d, 0.01d);
    }

    [Fact]
    public void CoordinatesOutsideTheCurveHaveNoMatches()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, 1d, -2d, 3d, 4d, (min, max) => min < 5d && max > 5d);
        Assert.Empty(values);
    }

    [Fact]
    public void SearchesGenericCoordinateBounds()
    {
        var values = BezierAlgorithms.SearchBounds4(0.01d, new Coord2(1d, 0d), new Coord2(-2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d),
            (min, max) => min.X < 1.5d && max.X > 1.5d);
        Assert.Single(values);
    }

    [Fact]
    public void ReturnsAllMatchingBranchesInRustTraversalOrder()
    {
        // Published flo_curves 0.8.0 archive oracle: a cubic that crosses x=0.4 three times.
        var values = BezierAlgorithms.SearchBounds4(0.01d, 0d, 2d, -1d, 1d,
            (min, max) => min < 0.4d && max > 0.4d);

        Assert.Equal(new[] { 0.849609375d, 0.568359375d, 0.0830078125d }, values);
    }

    [Fact]
    public void CurveSearchAndExtremityDefaultsMatchPinned080Results()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d),
            (new Coord2(2d, 0d), new Coord2(-1d, 0d)), new Coord2(1d, 0d));
        IBezierCurve<Curve<Coord2>, Coord2> sourceCurve = curve;

        var matches = sourceCurve.SearchWithBounds(0.01d, (min, max) => min.X < 0.4d && max.X > 0.4d);
        Assert.Equal([0.849609375d, 0.568359375d, 0.0830078125d], matches);

        var extremities = sourceCurve.FindExtremities();
        Assert.Equal(3, extremities.Count);
        Assert.Equal(1d, extremities[0]);
        Assert.Equal((30d + Math.Sqrt(180d)) / 60d, extremities[1], precision: 15);
        Assert.Equal((30d - Math.Sqrt(180d)) / 60d, extremities[2], precision: 15);
    }

    [Fact]
    public void CurveDefaultSearchWithBoundsForwardsItsControlPointsAndPredicate()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(1d, 0d),
            (new Coord2(-2d, 0d), new Coord2(3d, 0d)), new Coord2(4d, 0d));
        IBezierCurve<Curve<Coord2>, Coord2> curveApi = curve;
        bool Match(Coord2 min, Coord2 max) => min.X < 1.5d && max.X > 1.5d;

        var viaCurveDefault = curveApi.SearchWithBounds(0.01d, Match);
        var viaFreeFunction = BezierAlgorithms.SearchBounds4(0.01d, curve.StartPoint,
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, Match);

        Assert.Equal(viaFreeFunction, viaCurveDefault);
        Assert.Single(viaCurveDefault);
    }
}
