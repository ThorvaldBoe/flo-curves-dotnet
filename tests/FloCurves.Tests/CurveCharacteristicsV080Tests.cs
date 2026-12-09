using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveCharacteristicsV080Tests
{
    [Fact]
    public void DetectsPinnedLoopAndReturnsMatchingIntersectionParameters()
    {
        var curve = Curve<Coord2>.FromPoints(new(549.2899780273438d, 889.4202270507813d),
            (new(553.4288330078125d, 893.8638305664063d), new(542.5203247070313d, 889.04931640625d)),
            new(548.051025390625d, 891.1853637695313d));

        Assert.Equal(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(curve));
        var features = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        Assert.Equal(CurveFeatureKind.Loop, features.Kind);
        Assert.InRange(curve.PointAtPos(features.FirstT).DistanceTo(curve.PointAtPos(features.SecondT)), 0d, 0.01d);
    }

    [Fact]
    public void PublicCharacteristicsAndFeaturesExtensionsMatchPinnedLoopCases()
    {
        var first = Curve<Coord2>.FromPoints(new(110d, 150d),
            (new(287d, 227d), new(70d, 205d)), new(205d, 159d));
        var second = Curve<Coord2>.FromPoints(new(549.2899780273438d, 889.4202270507813d),
            (new(553.4288330078125d, 893.8638305664063d), new(542.5203247070313d, 889.04931640625d)),
            new(548.051025390625d, 891.1853637695313d));

        Assert.Equal(CurveCategory.Loop, first.Characteristics());

        var features = second.Features(0.01d);
        Assert.Equal(CurveFeatureKind.Loop, features.Kind);
        Assert.InRange(second.PointAtPos(features.FirstT).DistanceTo(second.PointAtPos(features.SecondT)), 0d, 0.01d);
    }

    [Fact]
    public void FindsPinnedSingleInflectionFeature()
    {
        var curve = Curve<Coord2>.FromPoints(new(278d, 260d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));

        Assert.Equal(CurveCategory.SingleInflectionPoint, BezierAlgorithms.CharacterizeCurve(curve));
        var feature = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        Assert.Equal(CurveFeatureKind.SingleInflectionPoint, feature.Kind);
        AssertInflection(curve, feature.FirstT);
    }

    [Fact]
    public void FindsPinnedDoubleInflectionFeatures()
    {
        var curve = Curve<Coord2>.FromPoints(new(56d, 162d), (new(238d, 232d), new(108d, 233d)), new(329d, 129d));

        Assert.Equal(CurveCategory.DoubleInflectionPoint, BezierAlgorithms.CharacterizeCurve(curve));
        var feature = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
        Assert.Equal(CurveFeatureKind.DoubleInflectionPoint, feature.Kind);
        AssertInflection(curve, feature.FirstT);
        AssertInflection(curve, feature.SecondT);
    }

    [Fact]
    public void ClassifiesPinnedLoopCuspArchAndParabolicCases()
    {
        var loop = Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var cusp = Curve<Coord2>.FromPoints(new(55d, 200d), (new(287d, 227d), new(55d, 227d)), new(287d, 200d));
        var arch = Curve<Coord2>.FromPoints(new(65d, 146d), (new(95d, 213d), new(249d, 218d)), new(256d, 181d));
        var cuspBoundary = Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 1d), new(1d, 1d)), new(3d, 0d));

        Assert.Equal(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(loop));
        Assert.Equal(CurveCategory.Cusp, BezierAlgorithms.CharacterizeCurve(cusp));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(arch));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(cuspBoundary));
    }

    [Fact]
    public void PreservesPinnedNonLoopAndReversalClassifications()
    {
        var notLoop = Curve<Coord2>.FromPoints(new(219d, 173d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var sourceNotLoop = Curve<Coord2>.FromPoints(new(215d, 214d), (new(123d, 129d), new(72d, 92d)), new(48d, 77d));
        var sourceNotLoopReversed = Curve<Coord2>.FromPoints(sourceNotLoop.EndPoint,
            (sourceNotLoop.ControlPoints.Control2, sourceNotLoop.ControlPoints.Control1), sourceNotLoop.StartPoint);
        var reverseDegenerate = Curve<Coord2>.FromPoints(new(55d, 200d), (new(131d, 200d), new(290d, 200d)), new(290d, 95d));
        var reversed = Curve<Coord2>.FromPoints(reverseDegenerate.EndPoint,
            (reverseDegenerate.ControlPoints.Control2, reverseDegenerate.ControlPoints.Control1), reverseDegenerate.StartPoint);

        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(notLoop));
        Assert.NotEqual(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(sourceNotLoopReversed));
        Assert.NotEqual(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(reverseDegenerate));
        Assert.NotEqual(CurveCategory.Loop, BezierAlgorithms.CharacterizeCurve(reversed));
        Assert.Equal(CurveFeatureKind.Linear, BezierAlgorithms.FeaturesForCurve(
            Curve<Coord2>.FromPoints(new(518d, 765d), (new(518d, 765d), new(163d, 611d)), new(163d, 611d)), 1e-5d).Kind);
    }

    [Fact]
    public void ClassifiesRemainingPinnedLoopNonLoopAndDegenerateFixtures()
    {
        var fixtures = new (Curve<Coord2> Curve, CurveCategory Expected)[]
        {
            (Curve<Coord2>.FromPoints(new(110d, 150d), (new(287d, 227d), new(70d, 205d)), new(205d, 159d)), CurveCategory.Loop),
            (Curve<Coord2>.FromPoints(new(161d, 191d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d)), CurveCategory.Loop),
            (Curve<Coord2>.FromPoints(new(205d, 159d), (new(81d, 219d), new(287d, 227d)), new(205d, 159d)), CurveCategory.Loop),
            (Curve<Coord2>.FromPoints(new(286d, 101d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d)), CurveCategory.Arch),
            (Curve<Coord2>.FromPoints(new(205d, 159d), (new(81d, 219d), new(287d, 227d)), new(206d, 159d)), CurveCategory.Arch),
            (Curve<Coord2>.FromPoints(new(215d, 214d), (new(123d, 129d), new(72d, 92d)), new(48d, 77d)), CurveCategory.Arch),
            (Curve<Coord2>.FromPoints(new(56d, 162d), (new(64d, 162d), new(72d, 162d)), new(128d, 162d)), CurveCategory.Linear),
            (Curve<Coord2>.FromPoints(new(56d, 162d), (new(64d, 162d), new(64d, 162d)), new(128d, 162d)), CurveCategory.Linear),
            (Curve<Coord2>.FromPoints(new(56d, 162d), (new(56d, 162d), new(56d, 162d)), new(128d, 162d)), CurveCategory.Linear),
            (Curve<Coord2>.FromPoints(new(518d, 765d), (new(518d, 765d), new(163d, 611d)), new(163d, 611d)), CurveCategory.Linear),
            (Curve<Coord2>.FromPoints(new(55d, 200d), (new(131d, 200d), new(290d, 200d)), new(290d, 95d)), CurveCategory.SingleInflectionPoint)
        };

        var arch2 = Curve<Coord2>.FromPoints(new(11d, 143d), (new(156d, 261d), new(23d, 278d)), new(24d, 200d));
        Assert.Equal(CurveCategory.Arch, BezierAlgorithms.CharacterizeCurve(arch2));

        foreach (var (curve, expected) in fixtures)
            Assert.Equal(expected, BezierAlgorithms.CharacterizeCurve(curve));
    }

    [Fact]
    public void FindsPinnedLoopFeatureForTheFirstSourceFixture()
    {
        var curve = Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        var features = BezierAlgorithms.FeaturesForCurve(curve, 0.01d);

        Assert.Equal(CurveFeatureKind.Loop, features.Kind);
        Assert.InRange(curve.PointAtPos(features.FirstT).DistanceTo(curve.PointAtPos(features.SecondT)), 0d, 0.01d);
    }

    [Fact]
    public void ClassifiesPinnedPointLinearAndDegenerateCurves()
    {
        var point = Curve<Coord2>.FromPoints(new(56d, 162d), (new(56d, 162d), new(56d, 162d)), new(56d, 162d));
        var line = Curve<Coord2>.FromPoints(new(56d, 162d), (new(64d, 162d), new(64d, 162d)), new(128d, 162d));
        var doubleInflection = Curve<Coord2>.FromPoints(new(56d, 162d), (new(72d, 172d), new(72d, 172d)), new(128d, 162d));

        Assert.Equal(CurveCategory.Point, BezierAlgorithms.CharacterizeCurve(point));
        Assert.Equal(CurveFeatureKind.Point, BezierAlgorithms.FeaturesForCurve(point, 0.01d).Kind);
        Assert.Equal(CurveCategory.Linear, BezierAlgorithms.CharacterizeCurve(line));
        Assert.Equal(CurveFeatureKind.Linear, BezierAlgorithms.FeaturesForCurve(line, 0.01d).Kind);
        Assert.Equal(CurveCategory.DoubleInflectionPoint, BezierAlgorithms.CharacterizeCurve(doubleInflection));
        var feature = BezierAlgorithms.FeaturesForCurve(doubleInflection, 0.01d);
        Assert.Equal(CurveFeatureKind.DoubleInflectionPoint, feature.Kind);
        Assert.Equal(0d, feature.FirstT);
        Assert.Equal(1d, feature.SecondT);
    }

    private static void AssertInflection(Curve<Coord2> curve, double t)
    {
        var (start, control1, control2, end) = (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        var (a, b, c) = BezierAlgorithms.Derivative4(start, control1, control2, end);
        var (u, v) = BezierAlgorithms.Derivative3(a, b, c);
        var firstDerivative = BezierAlgorithms.DeCasteljau3(t, a, b, c);
        var secondDerivative = BezierAlgorithms.DeCasteljau2(t, u, v);
        var curvatureCrossProduct = firstDerivative.X * secondDerivative.Y - firstDerivative.Y * secondDerivative.X;
        Assert.InRange(Math.Abs(curvatureCrossProduct), 0d, 0.0001d);
    }
}
