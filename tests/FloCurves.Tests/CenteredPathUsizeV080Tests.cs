using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class CenteredPathUsizeV080Tests
{
    [Fact]
    public void PathContourAcceptsAusizeBorderBeyondInt32()
    {
        if (nuint.Size < sizeof(ulong)) return;
        var path = RectanglePath();
        var border = checked((nuint)int.MaxValue + (nuint)3);

        var (contour, offset) = PathContour<Coord2>.CenterPath(new[] { path }, border);

        var expectedDimension = checked((nuint)2 * border + (nuint)12);
        Assert.Equal(new ContourSize(expectedDimension, expectedDimension), contour.Size);
        Assert.Equal(new Coord2(2d - (double)border - 1d, 2d - (double)border - 1d), offset);
    }

    [Fact]
    public void SignedCompatibilityOverloadsMatchUnsignedSmallBorder()
    {
        var path = RectanglePath();
        var paths = new[] { path };
        var unsignedBorder = PathContour<Coord2>.CenterPath(paths, (nuint)3);
        var signedBorder = PathContour<Coord2>.CenterPath(paths, 3);
        var unsignedField = PathDistanceField<Coord2>.CenterPath(paths, (nuint)3);
        var signedField = PathDistanceField<Coord2>.CenterPath(paths, 3);

        Assert.Equal(unsignedBorder.Contour.Size, signedBorder.Contour.Size);
        Assert.Equal(unsignedBorder.Offset, signedBorder.Offset);
        Assert.Equal(unsignedField.Field.FieldSize, signedField.Field.FieldSize);
        Assert.Equal(unsignedField.Offset, signedField.Offset);
    }

    [Fact]
    public void SignedCompatibilityOverloadsRejectNegativeBorders()
    {
        var paths = new[] { RectanglePath() };

        Assert.Throws<ArgumentOutOfRangeException>(() => PathContour<Coord2>.CenterPath(paths, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => PathDistanceField<Coord2>.CenterPath(paths, -1));
    }

    [Fact]
    public void PathDistanceFieldUsesTheUnsignedBorderForRasterDimensions()
    {
        var (field, offset) = PathDistanceField<Coord2>.CenterPath(new[] { RectanglePath() }, (nuint)3);

        Assert.Equal(new ContourSize(18, 18), field.FieldSize);
        Assert.Equal(new Coord2(-2d, -2d), offset);
        Assert.True(field.DistanceAtPoint(new ContourPosition(9, 9)) < 0d);
    }

    [Fact]
    public void CenterPathIgnoresDistantZeroAreaPathBoundsDuringUnion()
    {
        var distant = new Coord2(100d, 100d);
        var pointPath = BezierPathBuilder<Coord2>.Start(distant)
            .CurveTo((distant, distant), distant)
            .Build();
        var paths = new[] { RectanglePath(), pointPath };

        var (contour, offset) = PathContour<Coord2>.CenterPath(paths, 0);
        var (field, fieldOffset) = PathDistanceField<Coord2>.CenterPath(paths, 0);

        Assert.Equal(new ContourSize(12, 12), contour.Size);
        Assert.Equal(new Coord2(1d, 1d), offset);
        Assert.Equal(new ContourSize(12, 12), field.FieldSize);
        Assert.Equal(offset, fieldOffset);
    }

    private static BezierPath<Coord2> RectanglePath()
        => BezierPathBuilder<Coord2>.Start(new Coord2(2d, 2d))
            .LineTo(new Coord2(12d, 2d))
            .LineTo(new Coord2(12d, 12d))
            .LineTo(new Coord2(2d, 12d))
            .LineTo(new Coord2(2d, 2d))
            .Build();
}
