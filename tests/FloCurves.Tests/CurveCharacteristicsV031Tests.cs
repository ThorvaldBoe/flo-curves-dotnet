using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveCharacteristicsV031Tests
{
    [Fact]
    public void ClassifiesTheExactIntegrationLoopFixture()
    {
        var curve = Curve<Coord2>.FromPoints(new(110d, 150d),
            (new(287d, 227d), new(70d, 205d)), new(205d, 159d));

        Assert.Equal(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(curve));
    }

    [Fact]
    public void DetectsPinnedLoopAndFindsItsFeatureParameters()
    {
        var curve = Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        Assert.Equal(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(curve));
        var feature = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        Assert.Equal(CurveFeatureKind.Loop, feature.Kind);
        Assert.InRange(curve.PointAtPos(feature.FirstT).DistanceTo(curve.PointAtPos(feature.SecondT)), 0d, 0.01d);
    }

    [Fact]
    public void FindsPinnedIntegrationLoopFeature()
    {
        var curve = Curve<Coord2>.FromPoints(new(549.2899780273438d, 889.4202270507813d),
            (new(553.4288330078125d, 893.8638305664063d), new(542.5203247070313d, 889.04931640625d)),
            new(548.051025390625d, 891.1853637695313d));
        var feature = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        Assert.Equal(CurveFeatureKind.Loop, feature.Kind);
        Assert.InRange(curve.PointAtPos(feature.FirstT).DistanceTo(curve.PointAtPos(feature.SecondT)), 0d, 0.01d);
    }

    [Fact]
    public void PreservesPinnedReversedDegenerateInflectionClassification()
    {
        var curve = Curve<Coord2>.FromPoints(new(55d, 200d), (new(131d, 200d), new(290d, 200d)), new(290d, 95d));
        Assert.Equal(CurveCategory.SingleInflectionPoint, BezierAlgorithms.CharacterizeCurve(curve));
        var feature = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        Assert.Equal(CurveFeatureKind.SingleInflectionPoint, feature.Kind);
        Assert.Equal(0d, feature.FirstT);
    }

    [Fact]
    public void ReversedCollinearityMapsInteriorDoubleInflectionParameterLike031()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(-4d, 0d), new(-3d, 0d)), new(-5d, -2d));

        Assert.Equal(CurveCategory.SingleInflectionPoint, BezierAlgorithms.CharacterizeCurve(curve));
        var feature = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        Assert.Equal(CurveFeatureKind.DoubleInflectionPoint, feature.Kind);
        Assert.Equal(0d, feature.FirstT);
        Assert.Equal(0.8d, feature.SecondT);
    }

    [Fact]
    public void MatchesPinnedReversedNonLoopAndDegenerateClassifierFixtures()
    {
        var nonLoop = Curve<Coord2>.FromPoints(new(215d, 214d), (new(123d, 129d), new(72d, 92d)), new(48d, 77d));
        var reversedNonLoop = Curve<Coord2>.FromPoints(new(48d, 77d), (new(72d, 92d), new(123d, 129d)), new(215d, 214d));
        var overlappingLine = Curve<Coord2>.FromPoints(new(56d, 162d), (new(64d, 162d), new(64d, 162d)), new(128d, 162d));
        var twoControlLine = Curve<Coord2>.FromPoints(new(56d, 162d), (new(56d, 162d), new(56d, 162d)), new(128d, 162d));
        var degenerateCubic = Curve<Coord2>.FromPoints(new(56d, 162d), (new(72d, 172d), new(72d, 172d)), new(128d, 162d));

        Assert.NotEqual(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(nonLoop));
        Assert.NotEqual(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(reversedNonLoop));
        Assert.Equal(CurveCategory.Linear, BezierAlgorithms.CharacterizeCurve(overlappingLine));
        Assert.Equal(CurveCategory.Linear, BezierAlgorithms.CharacterizeCurve(twoControlLine));
        Assert.Equal(CurveCategory.DoubleInflectionPoint, BezierAlgorithms.CharacterizeCurve(degenerateCubic));

        var features = BezierAlgorithms.FeaturesForCurve(degenerateCubic, 0.01d);
        Assert.Equal(CurveFeatureKind.DoubleInflectionPoint, features.Kind);
        Assert.True(IsInflectionPoint(degenerateCubic, features.FirstT));
        Assert.True(IsInflectionPoint(degenerateCubic, features.SecondT));
    }

    [Fact]
    public void MatchesPinnedCategoryAndFeatureCasesAcrossThe031Surface()
    {
        var loop = Curve<Coord2>.FromPoints(new(161d, 191d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var notLoop = Curve<Coord2>.FromPoints(new(286d, 101d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var cusp = Curve<Coord2>.FromPoints(new(55d, 200d), (new(287d, 227d), new(55d, 227d)), new(287d, 200d));
        var singleInflection = Curve<Coord2>.FromPoints(new(278d, 260d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var doubleInflection = Curve<Coord2>.FromPoints(new(56d, 162d), (new(238d, 232d), new(108d, 233d)), new(329d, 129d));
        var arch = Curve<Coord2>.FromPoints(new(11d, 143d), (new(156d, 261d), new(23d, 278d)), new(24d, 200d));
        var point = Curve<Coord2>.FromPoints(new(56d, 162d), (new(56d, 162d), new(56d, 162d)), new(56d, 162d));
        var line = Curve<Coord2>.FromPoints(new(56d, 162d), (new(64d, 162d), new(72d, 162d)), new(128d, 162d));

        Assert.Equal(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(loop));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(notLoop));
        Assert.Equal(CurveCategory.Cusp, BezierAlgorithms.CharacterizeCurve(cusp));
        Assert.Equal(CurveCategory.SingleInflectionPoint, BezierAlgorithms.CharacterizeCurve(singleInflection));
        Assert.Equal(CurveCategory.DoubleInflectionPoint, BezierAlgorithms.CharacterizeCurve(doubleInflection));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(arch));
        Assert.Equal(CurveCategory.Point, BezierAlgorithms.CharacterizeCurve(point));
        Assert.Equal(CurveCategory.Linear, BezierAlgorithms.CharacterizeCurve(line));

        Assert.Equal(CurveFeatureKind.SingleInflectionPoint, BezierAlgorithms.FeaturesForCurve(singleInflection, 0.01d).Kind);
        Assert.Equal(CurveFeatureKind.DoubleInflectionPoint, BezierAlgorithms.FeaturesForCurve(doubleInflection, 0.01d).Kind);
        Assert.Equal(CurveFeatureKind.Point, BezierAlgorithms.FeaturesForCurve(point, 0.01d).Kind);
        Assert.Equal(CurveFeatureKind.Linear, BezierAlgorithms.FeaturesForCurve(line, 0.01d).Kind);
    }

    [Fact]
    public void MatchesRemainingPinnedNotLoopAndArchInputs()
    {
        var notLoop1 = Curve<Coord2>.FromPoints(new(219d, 173d),
            (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var notLoop3 = Curve<Coord2>.FromPoints(new(205d, 159d),
            (new(81d, 219d), new(287d, 227d)), new(206d, 159d));
        var arch1 = Curve<Coord2>.FromPoints(new(65d, 146d),
            (new(95d, 213d), new(249d, 218d)), new(256d, 181d));

        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(notLoop1));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(notLoop3));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(arch1));
    }
    [Fact]
    public void FindsPinnedSimpleSelfIntersection()
    {
        var curve = Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        AssertIntersectionIsNear(curve, 0.01d);
    }

    [Fact]
    public void FindsPinnedWholeCurveLoopAtTheParameterBoundaries()
    {
        var curve = Curve<Coord2>.FromPoints(new(205d, 159d), (new(81d, 219d), new(287d, 227d)), new(205d, 159d));
        var intersection = AssertIntersectionIsNear(curve, 0.01d);
        Assert.True(intersection.FirstT <= 0d, $"t1={intersection.FirstT:R}");
        Assert.True(intersection.SecondT >= 1d, $"t2={intersection.SecondT:R}");
    }

    [Fact]
    public void FindsPinnedNarrowLoopSelfIntersection()
    {
        var curve = Curve<Coord2>.FromPoints(new(549.2899780273438d, 889.4202270507813d),
            (new(553.4288330078125d, 893.8638305664063d), new(542.5203247070313d, 889.04931640625d)),
            new(548.051025390625d, 891.1853637695313d));
        AssertIntersectionIsNear(curve, 0.01d);
    }

    [Fact]
    public void ReturnsNoSelfIntersectionForPinnedArch()
    {
        var curve = Curve<Coord2>.FromPoints(new(65d, 146d), (new(95d, 213d), new(249d, 218d)), new(256d, 181d));
        Assert.Null(BezierAlgorithms.FindSelfIntersectionPoint(curve, 0.01d));
    }

    private static (double FirstT, double SecondT) AssertIntersectionIsNear(Curve<Coord2> curve, double accuracy)
    {
        var result = BezierAlgorithms.FindSelfIntersectionPoint(curve, accuracy);
        Assert.NotNull(result);
        var intersection = result.Value;
        Assert.InRange(curve.PointAtPos(intersection.FirstT).DistanceTo(curve.PointAtPos(intersection.SecondT)), 0d, accuracy);
        return intersection;
    }

    private static bool IsInflectionPoint(Curve<Coord2> curve, double t)
    {
        var p0 = curve.StartPoint;
        var p1 = curve.ControlPoints.Control1;
        var p2 = curve.ControlPoints.Control2;
        var p3 = curve.EndPoint;
        var u = 1d - t;
        var firstX = 3d * (u * u * (p1.X - p0.X) + 2d * u * t * (p2.X - p1.X) + t * t * (p3.X - p2.X));
        var firstY = 3d * (u * u * (p1.Y - p0.Y) + 2d * u * t * (p2.Y - p1.Y) + t * t * (p3.Y - p2.Y));
        var secondX = 6d * (u * (p2.X - 2d * p1.X + p0.X) + t * (p3.X - 2d * p2.X + p1.X));
        var secondY = 6d * (u * (p2.Y - 2d * p1.Y + p0.Y) + t * (p3.Y - 2d * p2.Y + p1.Y));
        return Math.Abs(firstX * secondY - firstY * secondX) < 0.01d;
    }
}
