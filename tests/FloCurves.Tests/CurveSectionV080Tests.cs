using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveSectionV080Tests
{
    [Fact]
    public void SectionParametersAndPointsMapToTheOriginalCurve()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(2d, 3d), (new Coord2(4d, 5d), new Coord2(5d, 0d)), new Coord2(6d, 2d));
        var section = curve.Section(0.25d, 0.75d);
        for (var index = 0; index <= 10; index++)
        {
            var t = index / 10d;
            Assert.True(section.PointAtPos(t).DistanceTo(curve.PointAtPos(t * 0.5d + 0.25d)) < 0.0001d);
        }
        Assert.Equal((0.25d, 0.75d), section.OriginalCurveTValues());
        Assert.InRange(Math.Abs(section.SectionTForOriginalT(0.25d)), 0d, 0.01d);
        Assert.InRange(Math.Abs(section.SectionTForOriginalT(0.5d) - 0.5d), 0d, 0.01d);
        Assert.InRange(Math.Abs(section.SectionTForOriginalT(0.75d) - 1d), 0d, 0.01d);
    }

    [Fact]
    public void SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(2d, 3d), (new Coord2(4d, 5d), new Coord2(5d, 0d)), new Coord2(6d, 2d));
        var subsection = curve.Section(0.25d, 0.75d).Subsection(0.25d, 0.75d);
        Assert.Equal((0.375d, 0.625d), subsection.OriginalCurveTValues());
        var section = curve.Section(0.2d, 0.6d);
        Assert.InRange(Math.Abs(section.SectionTForOriginalT(0.2d)), 0d, 0.01d);
        Assert.InRange(Math.Abs(section.SectionTForOriginalT(0.4d) - 0.5d), 0d, 0.01d);
        Assert.InRange(Math.Abs(section.SectionTForOriginalT(0.6d) - 1d), 0d, 0.01d);
        var converted = section.ToCurve();
        for (var index = 0; index <= 10; index++)
        {
            var t = index / 10d;
            Assert.True(converted.PointAtPos(t).DistanceTo(curve.PointAtPos(t * 0.4d + 0.2d)) < 0.0001d);
        }
    }
}
