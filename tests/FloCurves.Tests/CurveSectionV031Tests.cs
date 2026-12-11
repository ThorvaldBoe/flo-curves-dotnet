using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveSectionV031Tests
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
        Assert.True(Math.Abs(section.SectionTForOriginalT(0.25d)) < 0.01d);
        Assert.True(Math.Abs(section.SectionTForOriginalT(0.5d) - 0.5d) < 0.01d);
        Assert.True(Math.Abs(section.SectionTForOriginalT(0.75d) - 1d) < 0.01d);
    }

    [Fact]
    public void SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(2d, 3d), (new Coord2(4d, 5d), new Coord2(5d, 0d)), new Coord2(6d, 2d));
        var subsection = curve.Section(0.25d, 0.75d).Subsection(0.25d, 0.75d);
        Assert.Equal((0.375d, 0.625d), subsection.OriginalCurveTValues());
        var section = curve.Section(0.2d, 0.6d);
        Assert.Equal((0.2d, 0.6d), section.OriginalCurveTValues());
        Assert.True(Math.Abs(section.SectionTForOriginalT(0.2d)) < 0.01d);
        Assert.True(Math.Abs(section.SectionTForOriginalT(0.4d) - 0.5d) < 0.01d);
        Assert.True(Math.Abs(section.SectionTForOriginalT(0.6d) - 1d) < 0.01d);
        var converted = Curve<Coord2>.FromCurve(section);
        for (var index = 0; index <= 10; index++)
        {
            var t = index / 10d;
            Assert.True(converted.PointAtPos(t).DistanceTo(curve.PointAtPos(t * 0.4d + 0.2d)) < 0.0001d);
        }
    }

    [Fact]
    public void CurveFactoryConvertsASectionThroughItsFromCurveDefault()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(2d, 3d),
            (new Coord2(4d, 5d), new Coord2(5d, 0d)), new Coord2(6d, 2d));
        var section = curve.Section(0.2d, 0.6d);

        var converted = Curve<Coord2>.FromCurve(section);

        for (var index = 0; index <= 10; index++)
        {
            var t = index / 10d;
            Assert.True(converted.PointAtPos(t).DistanceTo(curve.PointAtPos(t * 0.4d + 0.2d)) < 0.0001d);
        }
    }

    [Fact]
    public void GenericSectionRetainsCustomCurveImplementation()
    {
        var reference = Curve<Coord2>.FromPoints(new Coord2(2d, 3d),
            (new Coord2(4d, 5d), new Coord2(5d, 0d)), new Coord2(6d, 2d));
        var source = new CustomCurve(reference);
        IBezierCurve<CustomCurve, Coord2> curveContract = source;
        var section = curveContract.Section(0.25d, 0.75d);

        Assert.Equal((0.25d, 0.75d), section.OriginalCurveTValues());
        for (var index = 0; index <= 10; index++)
        {
            var t = index / 10d;
            Assert.True(section.PointAtPos(t).DistanceTo(reference.PointAtPos(t * 0.5d + 0.25d)) < 0.0001d);
        }

        var subsection = section.Subsection(0.25d, 0.75d);
        Assert.Equal((0.375d, 0.625d), subsection.OriginalCurveTValues());
        for (var index = 0; index <= 10; index++)
        {
            var t = index / 10d;
            Assert.True(subsection.PointAtPos(t).DistanceTo(reference.PointAtPos(t * 0.25d + 0.375d)) < 0.0001d);
        }
        Assert.Equal(section.OriginalCurveTValues(), section.Clone().OriginalCurveTValues());
    }

    private readonly struct CustomCurve : IBezierCurve<CustomCurve, Coord2>
    {
        private readonly Curve<Coord2> curve;
        public CustomCurve(Curve<Coord2> curve) => this.curve = curve;
        public Coord2 StartPoint => curve.StartPoint;
        public Coord2 EndPoint => curve.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => curve.ControlPoints;
        public CustomCurve Clone() => this;
    }
}
