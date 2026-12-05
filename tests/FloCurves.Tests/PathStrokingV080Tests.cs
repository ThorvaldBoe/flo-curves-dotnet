using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathStrokingV080Tests
{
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
    }

    [Theory]
    [InlineData(LineCap.Square, -1d, 11d)]
    [InlineData(LineCap.Round, -1d, 11d)]
    public void StrokeEndCapsExtendStraightPathByHalfWidth(LineCap cap, double expectedMinX, double expectedMaxX)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 0d)).Build();
        var options = new StrokeOptions().WithStartCap(cap).WithEndCap(cap);

        var stroke = Assert.Single(PathStroking.StrokePath(source, 2d, options));
        var (min, max) = stroke.BoundingBox();
        Assert.InRange(min.X, expectedMinX - 0.001d, expectedMinX + 0.001d);
        Assert.InRange(max.X, expectedMaxX - 0.001d, expectedMaxX + 0.001d);
    }

    [Fact]
    public void ClosedStrokeAroundRectangleReturnsClosedPath()
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(20d, 0d)).LineTo(new Coord2(20d, 10d))
            .LineTo(new Coord2(0d, 10d)).LineTo(new Coord2(0d, 0d)).Build();

        var stroke = Assert.Single(PathStroking.StrokePath(source, 2d, new StrokeOptions().WithClosed(true)));
        Assert.NotEmpty(stroke.Segments);
        Assert.Equal(stroke.StartPoint, stroke.Segments[^1].EndPoint);
    }

    [Fact]
    public void PinnedClosedPathStrokeRegressionReturnsOneClosedSubpath()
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
    }

    [Theory]
    [InlineData(LineJoin.Bevel)]
    [InlineData(LineJoin.Round)]
    [InlineData(LineJoin.Miter)]
    public void StrokeSupportsEveryPinnedJoinStyle(LineJoin join)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 0d)).LineTo(new Coord2(10d, 10d)).Build();

        var stroke = Assert.Single(PathStroking.StrokePath(source, 2d, new StrokeOptions().WithJoin(join)));
        Assert.Equal(stroke.StartPoint, stroke.Segments[^1].EndPoint);
        Assert.All(stroke.Segments, segment =>
        {
            Assert.True(double.IsFinite(segment.Control1.X) && double.IsFinite(segment.Control1.Y));
            Assert.True(double.IsFinite(segment.Control2.X) && double.IsFinite(segment.Control2.Y));
            Assert.True(double.IsFinite(segment.EndPoint.X) && double.IsFinite(segment.EndPoint.Y));
        });
    }

    [Fact]
    public void StrokeCanRemoveInteriorOverlaps()
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(20d, 0d)).LineTo(new Coord2(20d, 10d))
            .LineTo(new Coord2(0d, 10d)).LineTo(new Coord2(0d, 0d)).Build();

        var paths = PathStroking.StrokePath(source, 2d,
            new StrokeOptions().WithClosed(true).WithRemoveInteriorPoints());
        Assert.NotEmpty(paths);
        Assert.All(paths, path => Assert.NotEmpty(path.Segments));
    }
}
