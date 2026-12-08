using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathTrickyRayV080Tests
{
    [Fact]
    public void DifficultRayKeepsEightHitsBeforeAndAfterTrickyPathSelfCollision()
    {
        var path = TrickyPath();
        var rayStart = new Coord2(344.7127586558301d, 702.311674360346d);
        var rayEnd = new Coord2(344.6914625870749d, 702.2935114955856d);
        var before = GraphPath<Coord2, int>.FromPath(path, 1);
        Assert.Equal((nuint)46, before.NumPoints);
        Assert.Equal(46, before.AllEdgeRefs().Count);
        Assert.Equal(8, before.RayCollisions(rayStart, rayEnd).Count);

        var after = GraphPath<Coord2, int>.FromPath(path, 1);
        after.SelfCollide(0.01d);
        Assert.Equal((nuint)88, after.NumPoints);
        Assert.Equal(130, after.AllEdgeRefs().Count);
        Assert.Equal(8, after.RayCollisions(rayStart, rayEnd).Count);
    }

    [Fact]
    public void RaysFromEveryTrickyEdgeMidpointRemainEvenAfterSelfCollision()
    {
        var graph = GraphPath<Coord2, int>.FromPath(TrickyPath(), 1);
        graph.SelfCollide(0.01d);
        var hitCounts = graph.AllEdges().Select(edge =>
        {
            var curve = edge.ToCurve();
            var target = curve.PointAtPos(0.5d);
            var ray = (target, target + curve.NormalAtPos(0.5d));
            return graph.RayCollisions(ray.Item1, ray.Item2).Count;
        }).ToArray();
        Assert.Equal(130, hitCounts.Length);
        Assert.Equal(766, hitCounts.Sum());
        Assert.All(hitCounts, count => Assert.Equal(0, count % 2));
    }
private static BezierPath<Coord2> TrickyPath() {
    return BezierPathBuilder<Coord2>.Start(new Coord2(266.4305, 634.9583))
        .CurveTo((new Coord2(267.89352, 634.96545), new Coord2(276.2691, 647.3115)), new Coord2(283.95255, 660.0379))
        .CurveTo((new Coord2(287.94046, 666.35474), new Coord2(291.91766, 672.60645)), new Coord2(295.15033, 677.43414))
        .CurveTo((new Coord2(296.7672, 679.91516), new Coord2(298.1211, 681.9124)), new Coord2(299.32123, 683.47577))
        .CurveTo((new Coord2(299.95978, 684.32623), new Coord2(300.40076, 684.9176)), new Coord2(300.98044, 685.51074))
        .CurveTo((new Coord2(301.33307, 685.8545), new Coord2(301.51462, 686.0718)), new Coord2(301.92783, 686.3648))
        .CurveTo((new Coord2(302.63144, 686.6535), new Coord2(302.6845, 686.9835)), new Coord2(303.79065, 687.13))
        .CurveTo((new Coord2(308.23322, 698.75146), new Coord2(314.235, 706.79364)), new Coord2(320.5527, 711.571))
        .CurveTo((new Coord2(323.84628, 713.9084), new Coord2(326.7522, 715.38696)), new Coord2(329.93036, 715.9504))
        .CurveTo((new Coord2(333.10065, 716.4182), new Coord2(336.06982, 716.2095)), new Coord2(338.80997, 715.17615))
        .CurveTo((new Coord2(344.1068, 713.1569), new Coord2(348.558, 708.8886)), new Coord2(352.09903, 704.2416))
        .CurveTo((new Coord2(355.6339, 699.64606), new Coord2(358.63943, 694.3838)), new Coord2(361.0284, 690.2511))
        .CurveTo((new Coord2(352.29608, 691.48425), new Coord2(348.7531, 697.58563)), new Coord2(344.9467, 702.02875))
        .CurveTo((new Coord2(343.1644, 704.2118), new Coord2(340.9616, 706.1748)), new Coord2(338.98895, 707.4077))
        .CurveTo((new Coord2(337.17404, 708.7338), new Coord2(334.93362, 709.2896)), new Coord2(332.94815, 709.3193))
        .CurveTo((new Coord2(338.20477, 716.0944), new Coord2(342.99326, 713.658)), new Coord2(346.69864, 710.2048))
        .CurveTo((new Coord2(350.41446, 706.8076), new Coord2(353.61026, 702.4266)), new Coord2(356.28525, 698.20306))
        .CurveTo((new Coord2(358.8071, 690.86554), new Coord2(368.403, 680.78076)), new Coord2(364.57346, 683.4333))
        .CurveTo((new Coord2(370.74402, 683.10126), new Coord2(380.93408, 677.46747)), new Coord2(391.3346, 669.7194))
        .CurveTo((new Coord2(401.82745, 661.6356), new Coord2(411.92975, 652.304)), new Coord2(416.44824, 642.7813))
        .CurveTo((new Coord2(421.56387, 630.7548), new Coord2(419.29, 605.44073)), new Coord2(418.97845, 598.63885))
        .CurveTo((new Coord2(416.0324, 600.9351), new Coord2(416.06793, 605.21173)), new Coord2(415.80798, 610.2456))
        .CurveTo((new Coord2(418.3617, 603.8127), new Coord2(419.7235, 595.5345)), new Coord2(417.99966, 597.9464))
        .CurveTo((new Coord2(417.83536, 597.29565), new Coord2(417.6163, 596.428)), new Coord2(417.452, 595.7772))
        .CurveTo((new Coord2(415.13226, 598.33954), new Coord2(417.1024, 601.5625)), new Coord2(415.80798, 610.2456))
        .CurveTo((new Coord2(419.39615, 605.133), new Coord2(419.15756, 600.892)), new Coord2(418.97845, 598.63885))
        .CurveTo((new Coord2(415.9, 605.6454), new Coord2(416.15115, 630.697)), new Coord2(410.98987, 640.1752))
        .CurveTo((new Coord2(407.398, 647.65436), new Coord2(397.31293, 657.55756)), new Coord2(387.45657, 664.45013))
        .CurveTo((new Coord2(377.50784, 671.67847), new Coord2(367.18683, 676.76263)), new Coord2(364.60056, 676.3969))
        .CurveTo((new Coord2(356.0477, 679.03125), new Coord2(358.2825, 685.37573)), new Coord2(350.3949, 694.47205))
        .CurveTo((new Coord2(347.86517, 698.46545), new Coord2(345.09418, 702.3025)), new Coord2(342.02982, 705.0691))
        .CurveTo((new Coord2(338.955, 707.7797), new Coord2(336.14987, 709.45294)), new Coord2(332.94815, 709.3193))
        .CurveTo((new Coord2(336.5865, 716.2577), new Coord2(339.58755, 714.99677)), new Coord2(342.64694, 713.29364))
        .CurveTo((new Coord2(345.54865, 711.4972), new Coord2(347.85297, 709.2183)), new Coord2(350.22574, 706.551))
        .CurveTo((new Coord2(354.72943, 701.2933), new Coord2(358.0882, 695.26)), new Coord2(361.0284, 690.2511))
        .CurveTo((new Coord2(352.55414, 690.95703), new Coord2(349.8117, 695.7842)), new Coord2(346.5798, 700.0057))
        .CurveTo((new Coord2(343.354, 704.1756), new Coord2(340.01953, 707.4518)), new Coord2(336.43625, 708.6749))
        .CurveTo((new Coord2(334.73633, 709.2627), new Coord2(332.9918, 709.5996)), new Coord2(331.1653, 709.1589))
        .CurveTo((new Coord2(329.34668, 708.8136), new Coord2(326.97275, 707.9294)), new Coord2(324.69394, 706.071))
        .CurveTo((new Coord2(319.86685, 702.45667), new Coord2(313.55374, 694.77545)), new Coord2(307.1513, 682.14154))
        .CurveTo((new Coord2(305.31448, 680.437), new Coord2(305.08902, 680.6507)), new Coord2(305.46603, 680.73413))
        .CurveTo((new Coord2(305.55258, 680.8219), new Coord2(305.35938, 680.745)), new Coord2(305.29236, 680.7117))
        .CurveTo((new Coord2(305.03268, 680.5507), new Coord2(304.45453, 680.05615)), new Coord2(303.91962, 679.53674))
        .CurveTo((new Coord2(302.7728, 678.36035), new Coord2(301.16226, 676.48175)), new Coord2(299.40033, 674.3327))
        .CurveTo((new Coord2(295.8753, 669.90015), new Coord2(291.43716, 663.8746)), new Coord2(286.9764, 657.9508))
        .CurveTo((new Coord2(277.76248, 646.196), new Coord2(269.10742, 634.2079)), new Coord2(266.40128, 634.45917))
        .CurveTo((new Coord2(266.42087, 634.7936), new Coord2(266.41122, 634.6289)), new Coord2(266.4305, 634.9583))
        .Build();
}
}
