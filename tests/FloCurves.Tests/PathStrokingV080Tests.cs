using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathStrokingV080Tests
{
    [Fact]
    public void StrokeOptionsPartialOrderingMatchesRustFieldOrderAndNanUnorderedness()
    {
        var defaults = new StrokeOptions();
        var higherAccuracy = defaults.WithAccuracy(0.2d);
        Assert.Equal(-1, defaults.PartialCompareTo(higherAccuracy));
        Assert.Equal(1, higherAccuracy.PartialCompareTo(defaults));
        Assert.Equal(0, defaults.PartialCompareTo(new StrokeOptions()));
        Assert.Equal(0, defaults.PartialCompareTo(default));

        var laterEnumField = defaults.WithJoin(LineJoin.Miter);
        Assert.Equal(1, defaults.PartialCompareTo(laterEnumField));
        Assert.Equal(1, higherAccuracy.PartialCompareTo(defaults.WithMinSampleDistance(double.NaN)));

        var nanAccuracy = defaults.WithAccuracy(double.NaN);
        Assert.Null(nanAccuracy.PartialCompareTo(defaults));
        Assert.Null(defaults.PartialCompareTo(nanAccuracy));
    }

    private static void AssertStrokeMatchesPinnedOracle(IBezierPath<Coord2> path, string fixture)
    {
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var counts = lines[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal(1, int.Parse(counts[1], System.Globalization.CultureInfo.InvariantCulture));
        var pathFields = lines.Single(line => line.StartsWith("path,", StringComparison.Ordinal)).Split(',');
        Assert.Equal(5, pathFields.Length);
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        var expectedStart = new Coord2(Number(pathFields[2]), Number(pathFields[3]));
        Assert.InRange(path.StartPoint.DistanceTo(expectedStart), 0d, 1e-6d);
        Assert.Equal(int.Parse(pathFields[4], System.Globalization.CultureInfo.InvariantCulture), path.Segments.Count);
        var segmentRows = lines.Where(line => line.StartsWith("segment,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).OrderBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(path.Segments.Count, segmentRows.Length);
        var currentStart = path.StartPoint;
        for (var index = 0; index < path.Segments.Count; index++)
        {
            var fields = segmentRows[index];
            Assert.Equal(11, fields.Length);
            var expected = fields.Skip(3).Select(Number).ToArray();
            var segment = path.Segments[index];
            var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
            Assert.Equal(expected.Length, actual.Length);
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            currentStart = segment.EndPoint;
        }
    }

    [Fact]
    public void DefaultStrokeOfStraightPathProducesClosedButtOutline()
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 0d)).Build();

        var stroke = Assert.Single(PathStroking.StrokePath(source, 2d));
        Assert.NotEmpty(stroke.Segments);
        Assert.Equal(stroke.StartPoint, stroke.Segments[^1].EndPoint);
        var (min, max) = stroke.BoundingBox();
        Assert.InRange(min.Y, -1.000001d, -0.999999d);
        Assert.InRange(max.Y, 0.999999d, 1.000001d);
        Assert.InRange(min.X, -0.000001d, 0.000001d);
        Assert.InRange(max.X, 9.999999d, 10.000001d);

        var zeroValueOptions = Assert.Single(PathStroking.StrokePath(source, 2d, default(StrokeOptions)));
        Assert.Equal(stroke.Segments, zeroValueOptions.Segments);
    }

    [Theory]
    [InlineData(LineCap.Butt)]
    [InlineData(LineCap.Square)]
    [InlineData(LineCap.Round)]
    public void NonButtCapOptionsRemainNoOpsInThePinned080Baseline(LineCap cap)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 0d)).Build();

        // The published 0.8.0 stroke.rs exposes these options but leaves cap
        // geometry as a TODO, so both settings preserve the butt-cap output.
        var butt = Assert.Single(PathStroking.StrokePath(source, 2d,
            new StrokeOptions().WithStartCap(LineCap.Butt).WithEndCap(LineCap.Butt)));
        var configured = Assert.Single(PathStroking.StrokePath(source, 2d,
            new StrokeOptions().WithStartCap(cap).WithEndCap(cap)));
        Assert.Equal(butt.StartPoint, configured.StartPoint);
        Assert.Equal(butt.Segments, configured.Segments);
    }

    [Fact]
    public void ClosedInputPathProducesAClosedStrokeWithoutASeparateOption()
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(20d, 0d)).LineTo(new Coord2(20d, 10d))
            .LineTo(new Coord2(0d, 10d)).LineTo(new Coord2(0d, 0d)).Build();

        var stroke = Assert.Single(PathStroking.StrokePath(source, 2d));
        Assert.NotEmpty(stroke.Segments);
        Assert.Equal(stroke.StartPoint, stroke.Segments[^1].EndPoint);
    }

    [Fact]
    public void PinnedClosedInputStrokeRegressionReturnsOneClosedSubpath()
    {
        var source = BezierPathBuilder<Coord2>.Start(new(-0.4241647720336914, -0.5655260682106018))
            .CurveTo((new(-0.42449551820755005, -0.5624192953109741), new(-0.42483407258987427, -0.5598203539848328)), new(-0.42421942949295044, -0.5567578077316284))
            .CurveTo((new(-0.4213106632232666, -0.5422917008399963), new(-0.4013028144836426, -0.541242241859436)), new(-0.3897610902786255, -0.5445390939712524))
            .CurveTo((new(-0.38367515802383423, -0.5462786555290222), new(-0.37594079971313477, -0.5489739775657654)), new(-0.37083661556243896, -0.5525599122047424))
            .CurveTo((new(-0.3617064952850342, -0.5589792132377625), new(-0.3560839891433716, -0.566072940826416)), new(-0.3501152992248535, -0.5752266049385071))
            .CurveTo((new(-0.3474694490432739, -0.5792812705039978), new(-0.3451542854309082, -0.5823802351951599)), new(-0.3430267572402954, -0.5867734551429749))
            .CurveTo((new(-0.3401283025741577, -0.5927551984786987), new(-0.3379720449447632, -0.5992813110351563)), new(-0.3365788459777832, -0.6057526469230652))
            .CurveTo((new(-0.33605802059173584, -0.6081719398498535), new(-0.33473503589630127, -0.6122525930404663)), new(-0.33617258071899414, -0.6146484613418579))
            .CurveTo((new(-0.33695387840270996, -0.6159505844116211), new(-0.3390554189682007, -0.6160208582878113)), new(-0.340242862701416, -0.61677086353302))
            .CurveTo((new(-0.34509706497192383, -0.6198411583900452), new(-0.36623769998550415, -0.6199765801429749)), new(-0.37046170234680176, -0.6194036602973938))
            .CurveTo((new(-0.38461530208587646, -0.6174792051315308), new(-0.39963871240615845, -0.611023485660553)), new(-0.40813350677490234, -0.599109411239624))
            .CurveTo((new(-0.413180410861969, -0.5920312404632568), new(-0.41695642471313477, -0.5837708711624146)), new(-0.42010748386383057, -0.5756927728652954))
            .CurveTo((new(-0.4211726188659668, -0.5729583501815796), new(-0.422487735748291, -0.5704115033149719)), new(-0.4234902858734131, -0.5676692724227905))
            .CurveTo((new(-0.42384183406829834, -0.5667083263397217), new(-0.4238600730895996, -0.5657370090484619)), new(-0.4242611527442932, -0.56480473279953))
            .CurveTo((new(-0.4243835210800171, -0.5645208358764648), new(-0.4241647720336914, -0.5653906464576721)), new(-0.4241647720336914, -0.5655260682106018))
            .Build();
        var options = new StrokeOptions().WithAccuracy(0.002d).WithMinSampleDistance(0.001d)
            .WithJoin(LineJoin.Bevel).WithStartCap(LineCap.Butt).WithEndCap(LineCap.Butt);

        var stroke = Assert.Single(PathStroking.StrokePath(source, 0.0026041667442768812d, options));
        Assert.NotEmpty(stroke.Segments);
        Assert.Equal(stroke.StartPoint, stroke.Segments[^1].EndPoint);
        AssertStrokeMatchesPinnedOracle(stroke,
            OperatingSystem.IsWindows() ? "path-stroke-closed-0.8.0-windows.csv" : "path-stroke-closed-0.8.0-linux.csv");
    }

    [Theory]
    [InlineData(LineJoin.Bevel, 8)]
    [InlineData(LineJoin.Round, 8)]
    [InlineData(LineJoin.Miter, 9)]
    public void StrokeMatchesPinnedJoinStyleGeometry(LineJoin join, int expectedSegments)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 0d)).LineTo(new Coord2(10d, 10d)).Build();

        var stroke = Assert.Single(PathStroking.StrokePath(source, 2d, new StrokeOptions().WithJoin(join)));
        Assert.Equal(stroke.StartPoint, stroke.Segments[^1].EndPoint);
        Assert.Equal(expectedSegments, stroke.Segments.Count);
        if (join == LineJoin.Round)
        {
            var outerJoin = stroke.Segments[5];
            Assert.InRange(outerJoin.Control1.DistanceTo(new Coord2(9d, 3.2189514164974597d)), 0d, 1e-7d);
            Assert.InRange(outerJoin.Control2.DistanceTo(new Coord2(13.21895141649746d, -1d)), 0d, 1e-7d);
            Assert.InRange(outerJoin.EndPoint.DistanceTo(new Coord2(10d, -1d)), 0d, 1e-7d);
        }
        else if (join == LineJoin.Miter)
        {
            Assert.InRange(stroke.Segments[5].EndPoint.DistanceTo(new Coord2(11d, -1d)), 0d, 1e-7d);
            Assert.InRange(stroke.Segments[6].EndPoint.DistanceTo(new Coord2(10d, -1d)), 0d, 1e-7d);
        }
        else
        {
            Assert.InRange(stroke.Segments[5].EndPoint.DistanceTo(new Coord2(10d, -1d)), 0d, 1e-7d);
        }
        Assert.All(stroke.Segments, segment =>
        {
            Assert.True(double.IsFinite(segment.Control1.X) && double.IsFinite(segment.Control1.Y));
            Assert.True(double.IsFinite(segment.Control2.X) && double.IsFinite(segment.Control2.Y));
            Assert.True(double.IsFinite(segment.EndPoint.X) && double.IsFinite(segment.EndPoint.Y));
        });
    }

    [Theory]
    [InlineData(LineJoin.Bevel, "bevel")]
    [InlineData(LineJoin.Round, "round")]
    [InlineData(LineJoin.Miter, "miter")]
    public void CurvedStrokeWithLineAndCurveJoinMatchesPinnedRustGeometry(LineJoin join, string joinName)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(5d, 0d))
            .CurveTo((new Coord2(7d, 0d), new Coord2(8d, 2d)), new Coord2(8d, 5d))
            .Build();
        var paths = PathStroking.StrokePath(source, 2d, new StrokeOptions()
            .WithAccuracy(0.002d).WithMinSampleDistance(0.001d).WithJoin(join));

        // The coordinates in this moderate-scale fixture are compared with a 1e-6
        // tolerance, so the Windows Rust oracle is also suitable for Linux runs.
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-stroke-join-curve-0.8.0-windows.csv"));
        var rows = lines.Skip(1).Select(line => line.Split(',')).Where(fields => fields[0] == joinName).ToArray();
        Assert.NotEmpty(rows);
        var groups = rows.GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key).ToArray();
        Assert.Equal(groups.Length, paths.Count);
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        for (var pathIndex = 0; pathIndex < groups.Length; pathIndex++)
        {
            var group = groups[pathIndex];
            var segmentRows = group.OrderBy(fields => int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var actualPath = paths[pathIndex];
            Assert.Equal(int.Parse(group.First()[2], System.Globalization.CultureInfo.InvariantCulture), actualPath.Segments.Count);
            Assert.InRange(actualPath.StartPoint.DistanceTo(new Coord2(Number(group.First()[3]), Number(group.First()[4]))), 0d, 1e-6d);
            Assert.Equal(actualPath.Segments.Count, segmentRows.Length);
            var currentStart = actualPath.StartPoint;
            for (var segmentIndex = 0; segmentIndex < segmentRows.Length; segmentIndex++)
            {
                var fields = segmentRows[segmentIndex];
                Assert.Equal(14, fields.Length);
                var expected = fields.Skip(6).Select(Number).ToArray();
                var segment = actualPath.Segments[segmentIndex];
                var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                currentStart = segment.EndPoint;
            }
        }
    }

    [Theory]
    [InlineData(LineJoin.Bevel, "bevel")]
    [InlineData(LineJoin.Round, "round")]
    [InlineData(LineJoin.Miter, "miter")]
    public void SelfCrossingStrokeCleanupMatchesPinnedRustGeometry(LineJoin join, string joinName)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 10d)).LineTo(new Coord2(0d, 10d)).LineTo(new Coord2(10d, 0d)).Build();
        var paths = PathStroking.StrokePath(source, 2d, new StrokeOptions()
            .WithAccuracy(0.002d).WithMinSampleDistance(0.001d).WithJoin(join).WithRemoveInteriorPoints());

        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-stroke-self-overlap-0.8.0-windows.csv"));
        var rows = lines.Skip(1).Select(line => line.Split(',')).Where(fields => fields[0] == joinName).ToArray();
        Assert.NotEmpty(rows);
        var groups = rows.GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key).ToArray();
        Assert.Equal(groups.Length, paths.Count);
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        for (var pathIndex = 0; pathIndex < groups.Length; pathIndex++)
        {
            var group = groups[pathIndex];
            var segmentRows = group.OrderBy(fields => int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var actualPath = paths[pathIndex];
            Assert.Equal(int.Parse(group.First()[2], System.Globalization.CultureInfo.InvariantCulture), actualPath.Segments.Count);
            Assert.InRange(actualPath.StartPoint.DistanceTo(new Coord2(Number(group.First()[3]), Number(group.First()[4]))), 0d, 1e-6d);
            Assert.Equal(actualPath.Segments.Count, segmentRows.Length);
            var currentStart = actualPath.StartPoint;
            for (var segmentIndex = 0; segmentIndex < segmentRows.Length; segmentIndex++)
            {
                var fields = segmentRows[segmentIndex];
                Assert.Equal(14, fields.Length);
                var expected = fields.Skip(6).Select(Number).ToArray();
                var segment = actualPath.Segments[segmentIndex];
                var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                currentStart = segment.EndPoint;
            }
        }
    }

    [Fact]
    public void CircularPathStrokeMatchesPinnedRustGeometry()
    {
        var source = new FloCurves.V0_8_0.Arc.Circle<Coord2>(new Coord2(100d, 200d), 20d).ToPath();
        var paths = PathStroking.StrokePath(source, 3d, new StrokeOptions()
            .WithAccuracy(0.002d).WithMinSampleDistance(0.001d).WithJoin(LineJoin.Miter));
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            OperatingSystem.IsWindows() ? "path-stroke-circle-0.8.0-windows.csv" : "path-stroke-circle-0.8.0-linux.csv"));
        var rows = lines.Skip(1).Select(line => line.Split(',')).ToArray();
        var groups = rows.GroupBy(fields => int.Parse(fields[0], System.Globalization.CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key).ToArray();
        Assert.Equal(groups.Length, paths.Count);
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        for (var pathIndex = 0; pathIndex < groups.Length; pathIndex++)
        {
            var group = groups[pathIndex];
            var segmentRows = group.OrderBy(fields => int.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var actualPath = paths[pathIndex];
            Assert.Equal(int.Parse(group.First()[1], System.Globalization.CultureInfo.InvariantCulture), actualPath.Segments.Count);
            Assert.InRange(actualPath.StartPoint.DistanceTo(new Coord2(Number(group.First()[2]), Number(group.First()[3]))), 0d, 1e-6d);
            Assert.Equal(actualPath.Segments.Count, segmentRows.Length);
            var currentStart = actualPath.StartPoint;
            for (var segmentIndex = 0; segmentIndex < segmentRows.Length; segmentIndex++)
            {
                var fields = segmentRows[segmentIndex];
                Assert.Equal(13, fields.Length);
                var expected = fields.Skip(5).Select(Number).ToArray();
                var segment = actualPath.Segments[segmentIndex];
                var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                currentStart = segment.EndPoint;
            }
        }
    }

    [Theory]
    [InlineData(1.25d, LineJoin.Bevel, "narrow_bevel")]
    [InlineData(1.25d, LineJoin.Round, "narrow_round")]
    [InlineData(1.25d, LineJoin.Miter, "narrow_miter")]
    [InlineData(3.5d, LineJoin.Bevel, "wide_bevel")]
    [InlineData(3.5d, LineJoin.Round, "wide_round")]
    [InlineData(3.5d, LineJoin.Miter, "wide_miter")]
    public void MultiCubicStrokeWidthsAndJoinsMatchPinnedRustGeometry(double width, LineJoin join, string caseName)
    {
        var source = BezierPathBuilder<Coord2>.Start(new(-6d, 0d))
            .CurveTo((new(-4d, 5d), new(-1d, 5d)), new(0d, 0d))
            .CurveTo((new(0d, -2d), new(2d, -4d)), new(3d, -1d))
            .CurveTo((new(4d, 2d), new(6d, 3d)), new(8d, 1d)).Build();
        var paths = PathStroking.StrokePath(source, width, new StrokeOptions()
            .WithAccuracy(0.002d).WithMinSampleDistance(0.001d).WithJoin(join));
        var fixture = OperatingSystem.IsWindows()
            ? "path-stroke-multi-cubic-0.8.0-windows.csv"
            : "path-stroke-multi-cubic-0.8.0-linux.csv";
        var rows = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Skip(1).Select(line => line.Split(','))
            .Where(fields => fields[0] == caseName).ToArray();
        Assert.NotEmpty(rows);
        var groups = rows.GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key).ToArray();
        Assert.Equal(groups.Length, paths.Count);
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        for (var pathIndex = 0; pathIndex < groups.Length; pathIndex++)
        {
            var group = groups[pathIndex];
            var segmentRows = group.OrderBy(fields => int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var actualPath = paths[pathIndex];
            Assert.Equal(int.Parse(group.First()[2], System.Globalization.CultureInfo.InvariantCulture), actualPath.Segments.Count);
            Assert.InRange(actualPath.StartPoint.DistanceTo(new Coord2(Number(group.First()[3]), Number(group.First()[4]))), 0d, 1e-6d);
            Assert.Equal(actualPath.Segments.Count, segmentRows.Length);
            var currentStart = actualPath.StartPoint;
            for (var segmentIndex = 0; segmentIndex < segmentRows.Length; segmentIndex++)
            {
                var fields = segmentRows[segmentIndex];
                Assert.Equal(14, fields.Length);
                var expected = fields.Skip(6).Select(Number).ToArray();
                var segment = actualPath.Segments[segmentIndex];
                var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                currentStart = segment.EndPoint;
            }
        }
    }
    [Fact]
    public void StrokeCanRemoveInteriorOverlaps()
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(20d, 0d)).LineTo(new Coord2(20d, 10d))
            .LineTo(new Coord2(0d, 10d)).LineTo(new Coord2(0d, 0d)).Build();

        var paths = PathStroking.StrokePath(source, 2d,
            new StrokeOptions().WithRemoveInteriorPoints());
        Assert.NotEmpty(paths);
        Assert.All(paths, path => Assert.NotEmpty(path.Segments));
    }
    [Fact]
    public void CurvedHairpinStrokeCleanupMatchesPinnedRustGeometry()
    {
        var source = BezierPathBuilder<Coord2>.Start(new(-10d, -1d))
            .CurveTo((new(-6.666666666666667d, -1d), new(-3.333333333333333d, -1d)), new(0d, -1d))
            .CurveTo((new(1.3333333333333333d, -1d), new(1.3333333333333333d, 1d)), new(0d, 1d))
            .CurveTo((new(-3.333333333333333d, 1d), new(-6.666666666666667d, 1d)), new(-10d, 1d))
            .Build();
        var cases = new (string Name, double Width, LineJoin Join, bool Cleanup)[]
        {
            ("w1_bevel_keep", 1d, LineJoin.Bevel, false), ("w1_bevel_cleanup", 1d, LineJoin.Bevel, true),
            ("w1_round_keep", 1d, LineJoin.Round, false), ("w1_round_cleanup", 1d, LineJoin.Round, true),
            ("w1_miter_keep", 1d, LineJoin.Miter, false), ("w1_miter_cleanup", 1d, LineJoin.Miter, true),
            ("w1_9_bevel_keep", 1.9d, LineJoin.Bevel, false), ("w1_9_bevel_cleanup", 1.9d, LineJoin.Bevel, true),
            ("w1_9_round_keep", 1.9d, LineJoin.Round, false), ("w1_9_round_cleanup", 1.9d, LineJoin.Round, true),
            ("w1_9_miter_keep", 1.9d, LineJoin.Miter, false), ("w1_9_miter_cleanup", 1.9d, LineJoin.Miter, true),
            ("w2_1_bevel_keep", 2.1d, LineJoin.Bevel, false), ("w2_1_bevel_cleanup", 2.1d, LineJoin.Bevel, true),
            ("w2_1_round_keep", 2.1d, LineJoin.Round, false), ("w2_1_round_cleanup", 2.1d, LineJoin.Round, true),
            ("w2_1_miter_keep", 2.1d, LineJoin.Miter, false), ("w2_1_miter_cleanup", 2.1d, LineJoin.Miter, true),
            ("w3_5_bevel_keep", 3.5d, LineJoin.Bevel, false), ("w3_5_bevel_cleanup", 3.5d, LineJoin.Bevel, true),
            ("w3_5_round_keep", 3.5d, LineJoin.Round, false), ("w3_5_round_cleanup", 3.5d, LineJoin.Round, true),
            ("w3_5_miter_keep", 3.5d, LineJoin.Miter, false), ("w3_5_miter_cleanup", 3.5d, LineJoin.Miter, true)
        };
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-stroke-hairpin-cleanup-0.8.0.csv"));
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        foreach (var testCase in cases)
        {
            var options = new StrokeOptions().WithAccuracy(0.002d).WithMinSampleDistance(0.001d).WithJoin(testCase.Join);
            if (testCase.Cleanup) options = options.WithRemoveInteriorPoints();
            var paths = PathStroking.StrokePath(source, testCase.Width, options);
            var rows = fixture.Skip(1).Select(line => line.Split(','))
                .Where(fields => fields[0] == testCase.Name).ToArray();
            Assert.NotEmpty(rows);
            var groups = rows.GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
                .OrderBy(group => group.Key).ToArray();
            Assert.Equal(groups.Length, paths.Count);
            if (testCase.Name.StartsWith("w2_1_", StringComparison.Ordinal) && testCase.Cleanup)
                Assert.Equal(2, paths.Count);

            for (var pathIndex = 0; pathIndex < groups.Length; pathIndex++)
            {
                var group = groups[pathIndex];
                var segmentRows = group.OrderBy(fields => int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var actualPath = paths[pathIndex];
                Assert.Equal(int.Parse(group.First()[2], System.Globalization.CultureInfo.InvariantCulture), actualPath.Segments.Count);
                Assert.InRange(actualPath.StartPoint.DistanceTo(new Coord2(Number(group.First()[3]), Number(group.First()[4]))), 0d, 1e-6d);
                Assert.Equal(actualPath.Segments.Count, segmentRows.Length);
                var currentStart = actualPath.StartPoint;
                for (var segmentIndex = 0; segmentIndex < segmentRows.Length; segmentIndex++)
                {
                    var fields = segmentRows[segmentIndex];
                    Assert.Equal(14, fields.Length);
                    var expected = fields.Skip(6).Select(Number).ToArray();
                    var segment = actualPath.Segments[segmentIndex];
                    var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                        segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                    Assert.Equal(expected.Length, actual.Length);
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                    currentStart = segment.EndPoint;
                }
            }
        }
    }
}
