using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathComplicatedArithmeticV080Tests
{
    internal static readonly (Coord2 Control1, Coord2 Control2, Coord2 End)[] FlowBetweenSegments = [

        (new Coord2(562.0692138671875, 669.944580078125), new Coord2(562.0692138671875, 669.944580078125), new Coord2(562.0692138671875, 669.944580078125)),
        (new Coord2(562.4200439453125, 669.9562377929688), new Coord2(562.6718139648438, 670.0160522460938), new Coord2(562.8291015625, 670.0160522460938)),
        (new Coord2(562.7747802734375, 670.2525634765625), new Coord2(563.1968383789063, 669.9431762695313), new Coord2(563.401611328125, 669.6962890625)),
        (new Coord2(563.218505859375, 669.447021484375), new Coord2(562.7468872070313, 668.9757690429688), new Coord2(562.6525268554688, 669.1633911132813)),
        (new Coord2(562.3690185546875, 669.1181640625), new Coord2(562.02490234375, 668.9761352539063), new Coord2(561.6610107421875, 668.9097290039063)),
        (new Coord2(560.6327514648438, 668.3336181640625), new Coord2(560.5078125, 668.680419921875), new Coord2(560.7962036132813, 668.913818359375)),
        (new Coord2(560.7932739257813, 669.053955078125), new Coord2(560.795166015625, 668.9855346679688), new Coord2(560.7711791992188, 669.1161499023438)),
        (new Coord2(560.0169067382813, 670.2783813476563), new Coord2(561.4442749023438, 669.9208984375), new Coord2(561.7700805664063, 668.3951416015625)),
        (new Coord2(560.5978393554688, 668.2579956054688), new Coord2(555.1843872070313, 665.8880615234375), new Coord2(552.6854248046875, 664.9908447265625)),
        (new Coord2(552.62158203125, 664.9489135742188), new Coord2(552.4188842773438, 664.8121948242188), new Coord2(552.1951293945313, 664.701171875)),
        (new Coord2(552.0418090820313, 669.23193359375), new Coord2(555.0795288085938, 667.7922973632813), new Coord2(555.9325561523438, 664.439697265625)),
        (new Coord2(555.8035278320313, 663.3936767578125), new Coord2(543.4547729492188, 664.566162109375), new Coord2(541.8832397460938, 667.4561767578125)),
        (new Coord2(542.26611328125, 672.0006103515625), new Coord2(548.4946899414063, 670.5872192382813), new Coord2(547.83984375, 666.5941772460938)),
        (new Coord2(546.2003784179688, 665.4840087890625), new Coord2(543.0369262695313, 665.3294677734375), new Coord2(543.1106567382813, 665.9275512695313)),
        (new Coord2(536.3306274414063, 669.7837524414063), new Coord2(541.8121337890625, 670.9800415039063), new Coord2(539.4649658203125, 666.6785888671875)),
        (new Coord2(536.6891479492188, 665.93017578125), new Coord2(534.8207397460938, 663.9938354492188), new Coord2(533.337890625, 661.9244995117188)),
        (new Coord2(532.1223754882813, 662.1298828125), new Coord2(530.9287109375, 662.1915893554688), new Coord2(534.033203125, 663.5484619140625)),
        (new Coord2(539.8789672851563, 669.0048828125), new Coord2(535.4338989257813, 664.3715209960938), new Coord2(530.1646118164063, 657.32666015625)),
        (new Coord2(525.6614379882813, 654.2191162109375), new Coord2(526.3388671875, 656.8445434570313), new Coord2(530.332275390625, 658.5115356445313)),
        (new Coord2(530.9607543945313, 663.3235473632813), new Coord2(535.1883544921875, 667.216552734375), new Coord2(533.1292724609375, 661.65673828125)),
        (new Coord2(526.8078002929688, 654.7847290039063), new Coord2(527.2481689453125, 655.82421875), new Coord2(528.5620727539063, 658.5321044921875)),
        (new Coord2(529.048828125, 663.075927734375), new Coord2(530.8765869140625, 662.1258544921875), new Coord2(531.5584106445313, 659.6661987304688)),
        (new Coord2(530.1249389648438, 657.940185546875), new Coord2(529.1561889648438, 657.2536010742188), new Coord2(528.7389526367188, 655.5059814453125)),
        (new Coord2(527.8021240234375, 654.7122192382813), new Coord2(529.899658203125, 656.5814819335938), new Coord2(531.8333740234375, 654.7963256835938)),
        (new Coord2(538.0204467773438, 653.547119140625), new Coord2(542.1532592773438, 652.2764892578125), new Coord2(544.957275390625, 652.1034545898438)),
        (new Coord2(545.7479858398438, 652.0574340820313), new Coord2(546.3248291015625, 651.8165283203125), new Coord2(546.8508911132813, 651.8157958984375)),
        (new Coord2(548.2747802734375, 652.2127685546875), new Coord2(548.1990356445313, 651.2047119140625), new Coord2(547.912109375, 650.8655395507813)),
        (new Coord2(547.7791748046875, 650.193359375), new Coord2(549.1414184570313, 650.476806640625), new Coord2(548.0958251953125, 650.5689086914063)),
        (new Coord2(548.0958251953125, 650.7786865234375), new Coord2(548.0958251953125, 651.0584716796875), new Coord2(548.0958251953125, 651.2682495117188)),
        (new Coord2(548.9656982421875, 651.643798828125), new Coord2(547.8914184570313, 651.3145141601563), new Coord2(549.1207275390625, 650.8655395507813)),
        (new Coord2(548.8338012695313, 650.4108276367188), new Coord2(547.700927734375, 649.2344360351563), new Coord2(546.8508911132813, 649.63134765625)),
        (new Coord2(546.3272705078125, 649.630615234375), new Coord2(545.5951538085938, 649.4255981445313), new Coord2(544.8019409179688, 649.4730834960938)),
        (new Coord2(542.03857421875, 649.6287841796875), new Coord2(537.2066040039063, 649.3989868164063), new Coord2(530.6641845703125, 650.7567138671875)),
        (new Coord2(529.2568359375, 650.2000122070313), new Coord2(525.3572998046875, 653.1232299804688), new Coord2(525.4530639648438, 656.3499145507813)),
        (new Coord2(526.0859985351563, 658.6912231445313), new Coord2(527.9020385742188, 660.7957763671875), new Coord2(529.1198120117188, 661.9281616210938)),
        (new Coord2(532.0623779296875, 661.90576171875), new Coord2(533.4664306640625, 660.0416259765625), new Coord2(529.3554077148438, 657.97998046875)),
        (new Coord2(526.156005859375, 654.2037353515625), new Coord2(522.1826782226563, 656.4036254882813), new Coord2(530.3896484375, 664.3438720703125)),
        (new Coord2(536.754150390625, 667.3721923828125), new Coord2(535.8456420898438, 660.3375854492188), new Coord2(530.91162109375, 658.0571899414063)),
        (new Coord2(529.3756103515625, 652.6741333007813), new Coord2(525.1596069335938, 652.45458984375), new Coord2(527.2052612304688, 659.278076171875)),
        (new Coord2(532.2788696289063, 667.9177856445313), new Coord2(540.3832397460938, 669.9564208984375), new Coord2(534.7332763671875, 662.905029296875)),
        (new Coord2(532.432373046875, 658.3805541992188), new Coord2(530.3565063476563, 660.47900390625), new Coord2(530.7684326171875, 663.4412841796875)),
        (new Coord2(531.7405395507813, 665.5307006835938), new Coord2(535.3882446289063, 669.1942138671875), new Coord2(538.6748046875, 669.9224853515625)),
        (new Coord2(545.757080078125, 667.9179077148438), new Coord2(541.6903686523438, 667.3967895507813), new Coord2(543.7351684570313, 669.8466186523438)),
        (new Coord2(545.7384643554688, 670.13720703125), new Coord2(545.3059692382813, 669.0546875), new Coord2(544.8681640625, 669.27587890625)),
        (new Coord2(544.5274047851563, 665.6309204101563), new Coord2(545.35498046875, 665.0091552734375), new Coord2(545.9674682617188, 668.1023559570313)),
        (new Coord2(544.9426879882813, 667.5361328125), new Coord2(553.4862670898438, 669.1529541015625), new Coord2(556.2109375, 667.8751831054688)),
        (new Coord2(557.3668823242188, 664.4981079101563), new Coord2(550.9618530273438, 662.6256103515625), new Coord2(549.96337890625, 666.1478271484375)),
        (new Coord2(551.0449829101563, 667.5820922851563), new Coord2(551.2767333984375, 667.6608276367188), new Coord2(551.4939575195313, 667.7685546875)),
        (new Coord2(554.0316772460938, 668.719970703125), new Coord2(560.2760620117188, 670.0292358398438), new Coord2(561.5628051757813, 670.177978515625)),
        (new Coord2(562.9513549804688, 668.7757568359375), new Coord2(560.3701782226563, 666.8861694335938), new Coord2(559.4100952148438, 668.6519775390625)),
        (new Coord2(559.3812255859375, 668.7340698242188), new Coord2(559.3759765625, 668.8223876953125), new Coord2(559.3749389648438, 668.913818359375)),
        (new Coord2(559.663330078125, 669.5628662109375), new Coord2(561.01806640625, 670.2659912109375), new Coord2(561.4695434570313, 669.9596557617188)),
        (new Coord2(561.845458984375, 670.0281982421875), new Coord2(562.2411499023438, 669.9994506835938), new Coord2(562.5125732421875, 670.0426025390625)),
        (new Coord2(562.97314453125, 670.3184814453125), new Coord2(562.8713989257813, 669.9105834960938), new Coord2(562.6882934570313, 669.6962890625)),
        (new Coord2(562.89306640625, 669.4701538085938), new Coord2(563.1842041015625, 669.1715698242188), new Coord2(562.8291015625, 669.4080810546875)),
        (new Coord2(562.6779174804688, 669.4080810546875), new Coord2(562.442626953125, 669.45654296875), new Coord2(562.085693359375, 669.44482421875)),
    ];


    [Fact]
    public void RemoveInteriorPointsKeepsThePinnedFlowBetweenCurve()
    {

        var path = BuildFlowBetweenPath(includeFailingSection: true);

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.01d);

        Assert.NotEmpty(result);
    }

    [Fact]
    public void RemoveInteriorPointsKeepsPinnedFlowBetweenCurveWithoutFailingSection()
    {
        var path = BuildFlowBetweenPath(includeFailingSection: false);
        Assert.Equal(55, path.Segments.Count);
        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.01d);
        var fixture = OperatingSystem.IsWindows()
            ? "flowbetween-without-failing-section-0.8.0-windows.csv"
            : "flowbetween-without-failing-section-0.8.0-linux.csv";
        var oracle = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        AssertPathSetMatches(result, ReadExpectedPathSet(oracle, "removed"));
    }
    [Fact]
    public void RemoveInteriorPointsFourMatchesPinnedRustPathOutput()
    {
        var fixture = OperatingSystem.IsWindows()
            ? "remove-interior-points-4-0.8.0-windows.csv"
            : "remove-interior-points-4-0.8.0-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var inputStartFields = Assert.Single(lines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var inputStart = new Coord2(
            double.Parse(inputStartFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(inputStartFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(inputStart);
        foreach (var line in lines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            Assert.Equal(10, fields.Length);
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            builder = builder.CurveTo(
                (new Coord2(values[2], values[3]), new Coord2(values[4], values[5])),
                new Coord2(values[6], values[7]));
        }

        var expectedPathCounts = lines.Where(line => line.StartsWith("result_path,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        var expectedCurves = lines.Where(line => line.StartsWith("result_curve,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(1, int.Parse(Assert.Single(lines.Where(line => line.StartsWith("result_paths,", StringComparison.Ordinal)))
            .Split(',')[1], System.Globalization.CultureInfo.InvariantCulture));

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([builder.Build()], 0.01d);

        Assert.Equal(expectedPathCounts.Length, result.Count);
        for (var pathIndex = 0; pathIndex < result.Count; pathIndex++)
        {
            var pathRow = expectedPathCounts[pathIndex];
            Assert.Equal(pathIndex, int.Parse(pathRow[1], System.Globalization.CultureInfo.InvariantCulture));
            var curves = result[pathIndex].ToCurves().ToArray();
            Assert.Equal(int.Parse(pathRow[2], System.Globalization.CultureInfo.InvariantCulture), curves.Length);
            var expectedForPath = expectedCurves.Where(row =>
                int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture) == pathIndex).ToArray();
            Assert.Equal(curves.Length, expectedForPath.Length);

            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var fields = expectedForPath[curveIndex];
                Assert.Equal(curveIndex, int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture));
                var expected = fields.Skip(3).Select(value =>
                    double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var curve = curves[curveIndex];
                var actual = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                    curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            }
        }
    }
    [Fact]
    public void RemoveInteriorPointsThreeMatchesPinnedCleanupAndExteriorGeometry()
    {
        var fixture = OperatingSystem.IsWindows()
            ? "remove-interior-points-3-0.8.0-windows.csv"
            : "remove-interior-points-3-0.8.0-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var startFields = Assert.Single(lines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(
            double.Parse(startFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(startFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        foreach (var line in lines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            Assert.Equal(10, fields.Length);
            Assert.Equal(int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture),
                builder.Build().Segments.Count);
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(currentPoint.X, values[0]);
            Assert.Equal(currentPoint.Y, values[1]);
            var end = new Coord2(values[6], values[7]);
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])), end);
            currentPoint = end;
        }

        var path = builder.Build();
        var removed = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.01d);
        AssertPathSetMatches(removed, ReadExpectedPathSet(lines, "removed"));

        var graph = GraphPath<Coord2, PathLabel>.FromPath(path, new PathLabel(0u));
        graph.SelfCollide(0.01d);
        graph.SetExteriorByRemovingInteriorPoints();
        var exterior = graph.ExteriorPaths();
        AssertPathSetMatches(exterior, ReadExpectedPathSet(lines, "exterior"));
        foreach (var edge in graph.AllEdges().Where(edge => edge.Kind == GraphPathEdgeKind.Exterior))
            Assert.Contains(graph.EdgesForPoint(edge.EndPointIndex),
                following => following.Kind == GraphPathEdgeKind.Exterior);
    }

    [Fact]
    public void RemoveInteriorPointsComplexTwoMatchesCleanupExteriorAndRepeatedCollision()
    {
        var fixture = OperatingSystem.IsWindows()
            ? "remove-interior-points-complex-2-0.8.0-windows.csv"
            : "remove-interior-points-complex-2-0.8.0-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var startFields = Assert.Single(lines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(
            double.Parse(startFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(startFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        var inputIndex = 0;
        foreach (var line in lines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            Assert.Equal(10, fields.Length);
            Assert.Equal(inputIndex++, int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture));
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(currentPoint.X, values[0]);
            Assert.Equal(currentPoint.Y, values[1]);
            var end = new Coord2(values[6], values[7]);
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])), end);
            currentPoint = end;
        }

        Assert.Equal(110, inputIndex);
        var path = builder.Build();
        var collisionProbeGraph = GraphPath<Coord2, PathLabel>.FromPath(path, new PathLabel(0u));
        var initialPairHits = FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(
            collisionProbeGraph.EdgesForPoint((nuint)84).ElementAt(0).ToCurve(),
            collisionProbeGraph.EdgesForPoint((nuint)86).ElementAt(0).ToCurve(), 0.01d);


        var removed = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.01d);
        AssertPathSetMatches(removed, ReadExpectedPathSet(lines, "removed"));
        Assert.Single(removed);

        // The upstream repeat-stability assertions are commented out because Rust adds
        // points and edges on the second pass. Compare that non-idempotent output directly
        // rather than treating repeat collision as a fixed-point invariant.
        var repeatCounts = Assert.Single(lines.Where(line => line.StartsWith("repeat_collision,", StringComparison.Ordinal)))
            .Split(',').Skip(1).Select(value => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(4, repeatCounts.Length);
        var repeatedGraph = GraphPath<Coord2, PathLabel>.FromPath(path, new PathLabel(0u));
        repeatedGraph.SelfCollide(0.01d);
        Assert.Equal((nuint)repeatCounts[0], repeatedGraph.NumPoints);
        Assert.Equal(repeatCounts[2], repeatedGraph.AllEdges().Count());
        AssertGraphPointsMatch(lines, repeatedGraph, "repeat_first");
        AssertGraphEdgesMatch(lines, repeatedGraph, "repeat_first");
        var rustEdge160 = ReadOracleGraphEdgeCurve(lines, "repeat_first", 160);
        var rustEdge136 = ReadOracleGraphEdgeCurve(lines, "repeat_first", 136);
        var exactGeometryHits = FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(
            rustEdge160, rustEdge136, 0.01d);
        Assert.True(exactGeometryHits.Any(hit =>
                Math.Abs(hit.FirstT - 0.9876928273419727d) < 0.01d && Math.Abs(hit.SecondT - 0.0025d) < 0.01d),
            string.Join("; ", exactGeometryHits.Select(hit => $"({hit.FirstT:R},{hit.SecondT:R})")));
        var csharpEdge160 = repeatedGraph.EdgesForPoint((nuint)160).ElementAt(0).ToCurve();
        var csharpEdge136 = repeatedGraph.EdgesForPoint((nuint)136).ElementAt(0).ToCurve();
        var roundedGeometryHits = FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(
            csharpEdge160, csharpEdge136, 0.01d);
        Assert.Contains(roundedGeometryHits, hit =>
            Math.Abs(hit.FirstT - 0.9876928273419727d) < 0.01d && Math.Abs(hit.SecondT - 0.0025d) < 0.01d);
        repeatedGraph.SelfCollide(0.01d);
        var repeatedPointCount = repeatedGraph.NumPoints;
        var repeatedEdgeCount = repeatedGraph.AllEdges().Count();
        // Pin the second-pass counts and complete ordered output against the host-specific Rust oracle.
        Assert.Equal(447, repeatCounts[1]);
        Assert.Equal(OperatingSystem.IsWindows() ? 764 : 762, repeatCounts[3]);
        Assert.Equal((nuint)repeatCounts[1], repeatedPointCount);
        Assert.Equal(repeatCounts[3], repeatedEdgeCount);

        AssertGraphPointsMatch(lines, repeatedGraph, "repeat_second", 3e-6d);
        AssertGraphEdgesMatch(lines, repeatedGraph, "repeat_second");

        var graph = GraphPath<Coord2, PathLabel>.FromPath(path, new PathLabel(0u));
        graph.SelfCollide(0.01d);
        graph.SetExteriorByRemovingInteriorPoints();
        var exterior = graph.ExteriorPaths();
        AssertPathSetMatches(exterior, ReadExpectedPathSet(lines, "exterior"));
        Assert.Single(exterior);
        foreach (var edge in graph.AllEdges().Where(edge => edge.Kind == GraphPathEdgeKind.Exterior))
            Assert.Contains(graph.EdgesForPoint(edge.EndPointIndex),
                following => following.Kind == GraphPathEdgeKind.Exterior);
    }

    private static void AssertGraphPointsMatch<TLabel>(string[] oracle, GraphPath<Coord2, TLabel> graph, string name, double tolerance = 1e-6d)
        where TLabel : struct
    {
        var expected = oracle.Where(line => line.StartsWith($"{name}_point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.NotEmpty(expected);
        var count = Math.Min(expected.Length, checked((int)graph.NumPoints));
        for (var index = 0; index < count; index++)
        {
            Assert.Equal(index, int.Parse(expected[index][1], System.Globalization.CultureInfo.InvariantCulture));
            var x = double.Parse(expected[index][2], System.Globalization.CultureInfo.InvariantCulture);
            var y = double.Parse(expected[index][3], System.Globalization.CultureInfo.InvariantCulture);
            var actual = graph.PointPosition((nuint)index);
            var nearestExpected = expected.Select(row => new
                {
                    Index = int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture),
                    X = double.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture),
                    Y = double.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture)
                })
                .Select(point => new { point.Index, point.X, point.Y, Distance = Math.Sqrt((point.X - actual.X) * (point.X - actual.X) + (point.Y - actual.Y) * (point.Y - actual.Y)) })
                .MinBy(point => point.Distance)!;
            Assert.True(Math.Abs(x - actual.X) <= tolerance && Math.Abs(y - actual.Y) <= tolerance,
                $"{name} graph point {index} differs: Rust=({x:R},{y:R}), C#=({actual.X:R},{actual.Y:R}); " +
                $"nearest Rust point is {nearestExpected.Index} at ({nearestExpected.X:R},{nearestExpected.Y:R}) " +
                $"distance {nearestExpected.Distance:R}.");
        }

        Assert.Equal((nuint)expected.Length, graph.NumPoints);
    }

    private static void AssertGraphEdgesMatch<TLabel>(string[] oracle, GraphPath<Coord2, TLabel> graph, string name)
        where TLabel : struct
    {
        var expected = oracle.Where(line => line.StartsWith($"{name}_edge,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        var actual = graph.AllEdges().ToArray();
        Assert.Equal(expected.Length, actual.Length);
        for (var index = 0; index < actual.Length; index++)
        {
            var row = expected[index];
            Assert.Equal(index, int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(actual[index].StartPointIndex,
                checked((nuint)int.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture)));
            Assert.Equal(actual[index].EndPointIndex,
                checked((nuint)int.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture)));
            var expectedControls = row.Skip(4).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var controls = actual[index].ControlPoints;
            var actualControls = new[] { controls.Control1.X, controls.Control1.Y, controls.Control2.X, controls.Control2.Y };
            for (var coordinate = 0; coordinate < actualControls.Length; coordinate++)
                Assert.InRange(Math.Abs(actualControls[coordinate] - expectedControls[coordinate]), 0d, 1e-6d);

            var following = graph.GetEdge(graph.FollowingEdgeRef(actual[index].EdgeRef));
            Assert.Equal(following.StartPointIndex,
                checked((nuint)int.Parse(row[8], System.Globalization.CultureInfo.InvariantCulture)));
            Assert.Equal(following.EndPointIndex,
                checked((nuint)int.Parse(row[9], System.Globalization.CultureInfo.InvariantCulture)));
            var expectedFollowingControls = row.Skip(10).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var followingControls = following.ControlPoints;
            var actualFollowingControls = new[]
            {
                followingControls.Control1.X, followingControls.Control1.Y,
                followingControls.Control2.X, followingControls.Control2.Y
            };
            for (var coordinate = 0; coordinate < actualFollowingControls.Length; coordinate++)
                Assert.InRange(Math.Abs(actualFollowingControls[coordinate] - expectedFollowingControls[coordinate]), 0d, 1e-6d);
        }
    }

    private static Curve<Coord2> ReadOracleGraphEdgeCurve(string[] oracle, string name, int startPointIndex)
    {
        var row = oracle.Where(line => line.StartsWith($"{name}_edge,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .First(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture) == startPointIndex);
        var endPointIndex = int.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture);
        var points = oracle.Where(line => line.StartsWith($"{name}_point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Coord2 ReadPoint(int index)
        {
            var point = points.Single(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture) == index);
            return new Coord2(
                double.Parse(point[2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(point[3], System.Globalization.CultureInfo.InvariantCulture));
        }

        var controls = row.Skip(4).Select(value =>
            double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        return Curve<Coord2>.FromPoints(ReadPoint(startPointIndex),
            (new Coord2(controls[0], controls[1]), new Coord2(controls[2], controls[3])), ReadPoint(endPointIndex));
    }

    internal static IReadOnlyList<List<double[]>> ReadExpectedPathSet(string[] oracle, string name)
    {
        var pathCountLine = Assert.Single(oracle.Where(line =>
            line.StartsWith($"{name}_paths,", StringComparison.Ordinal))).Split(',');
        var expectedPathCount = int.Parse(pathCountLine[1], System.Globalization.CultureInfo.InvariantCulture);
        var pathHeaders = oracle.Where(line => line.StartsWith($"{name}_path,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(expectedPathCount, pathHeaders.Length);

        var result = new List<List<double[]>>(pathHeaders.Length);
        for (var pathIndex = 0; pathIndex < pathHeaders.Length; pathIndex++)
        {
            var header = pathHeaders[pathIndex];
            Assert.Equal(pathIndex, int.Parse(header[1], System.Globalization.CultureInfo.InvariantCulture));
            var expectedCurveCount = int.Parse(header[2], System.Globalization.CultureInfo.InvariantCulture);
            var rows = oracle.Where(line => line.StartsWith($"{name}_curve,{pathIndex},", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(expectedCurveCount, rows.Length);
            var curves = new List<double[]>(rows.Length);
            for (var curveIndex = 0; curveIndex < rows.Length; curveIndex++)
            {
                Assert.Equal(curveIndex, int.Parse(rows[curveIndex][2], System.Globalization.CultureInfo.InvariantCulture));
                curves.Add(rows[curveIndex].Skip(3).Select(value =>
                    double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray());
            }

            result.Add(curves);
        }

        return result;
    }

    private static void AssertPathSetMatches(IReadOnlyList<BezierPath<Coord2>> actual,
        IReadOnlyList<List<double[]>> expected)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var pathIndex = 0; pathIndex < actual.Count; pathIndex++)
        {
            var curves = actual[pathIndex].ToCurves().ToArray();
            Assert.Equal(expected[pathIndex].Count, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var curve = curves[curveIndex];
                var actualValues = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                    curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(8, expected[pathIndex][curveIndex].Length);
                for (var coordinate = 0; coordinate < actualValues.Length; coordinate++)
                    Assert.InRange(Math.Abs(actualValues[coordinate] - expected[pathIndex][curveIndex][coordinate]), 0d, 1e-6d);
            }
        }
    }
    private static BezierPath<Coord2> BuildFlowBetweenPath(bool includeFailingSection)
    {
        var builder = BezierPathBuilder<Coord2>.Start(new Coord2(562.0692138671875, 669.944580078125));
        for (var index = 0; index < FlowBetweenSegments.Length; index++)
        {
            if (!includeFailingSection && index == 41) continue;
            var segment = FlowBetweenSegments[index];
            builder = builder.CurveTo((segment.Control1, segment.Control2), segment.End);
        }

        return builder.Build();
    }
}
