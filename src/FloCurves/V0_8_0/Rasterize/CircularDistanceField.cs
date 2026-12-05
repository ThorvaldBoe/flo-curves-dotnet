using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A signed distance field for a circle, sampled on a square grid.</summary>
public sealed class CircularDistanceField : IColumnSampledContour, ISampledSignedDistanceField<CircularDistanceField>
{
    private readonly double radius;
    private readonly double centerX;
    private readonly double centerY;

    private CircularDistanceField(double radius, double centerX, double centerY, int diameter)
        => (this.radius, this.centerX, this.centerY, Size) = (radius, centerX, centerY, new ContourSize(diameter, diameter));

    public ContourSize Size { get; }
    public ContourSize FieldSize => Size;
    public CircularDistanceField AsContour => this;
    public double Radius => radius;
    public double CenterX => centerX;
    public double CenterY => centerY;

    /// <summary>Creates a circular field, clamping negative radii to zero.</summary>
    public static CircularDistanceField WithRadius(double radius)
    {
        radius = radius < 0d ? 0d : radius;
        var center = Math.Ceiling(radius) + 1d;
        var diameter = unchecked((int)center) * 2 + 1;
        return new CircularDistanceField(radius, center, center, diameter);
    }

    /// <summary>Offsets the circle center and recalculates the square grid size.</summary>
    public CircularDistanceField WithCenterOffset(double x, double y)
    {
        var offsetCenterX = centerX + x;
        var offsetCenterY = centerY + y;
        var diameter = unchecked((int)Math.Floor(Math.Max(offsetCenterX, offsetCenterY))) * 2 + 1;
        return new CircularDistanceField(radius, offsetCenterX, offsetCenterY, diameter);
    }

    /// <summary>Creates a field centered at a position in a larger raster, returning its integer origin.</summary>
    public static (CircularDistanceField Field, ContourPosition Position)? CenteredAtPosition(double x, double y, double radius)
    {
        if (radius <= 0d) return null;

        var circle = WithRadius(radius);
        x -= circle.centerX + 1d;
        y -= circle.centerY + 1d;
        if (x < 0d || y < 0d) return null;

        var offsetX = x - Math.Floor(x);
        var offsetY = y - Math.Floor(y);
        circle = circle.WithCenterOffset(offsetX, offsetY);
        return (circle, new ContourPosition(unchecked((int)Math.Floor(x)), unchecked((int)Math.Floor(y))));
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        y -= centerY;
        if (Math.Abs(y) > radius) return Array.Empty<Interval1D>();
        var intercept = Math.Sqrt(radius * radius - y * y);
        return new[] { new Interval1D(centerX - intercept, centerX + intercept) };
    }

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
    {
        x -= centerX;
        if (Math.Abs(x) > radius) return Array.Empty<Interval1D>();
        var intercept = Math.Sqrt(radius * radius - x * x);
        return new[] { new Interval1D(centerY - intercept, centerY + intercept) };
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => RoundIntercepts(InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => RoundIntercepts(InterceptsOnColumn(x));

    public double DistanceAtPoint(ContourPosition position)
    {
        var offsetX = position.X - centerX;
        var offsetY = position.Y - centerY;
        return Math.Sqrt(offsetX * offsetX + offsetY * offsetY) - radius;
    }

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    private static IReadOnlyList<Interval1D> RoundIntercepts(IReadOnlyList<Interval1D> intercepts)
        => intercepts.Select(intercept => new Interval1D(Math.Ceiling(intercept.Start), Math.Ceiling(intercept.End)))
            .Where(intercept => !intercept.IsEmpty)
            .ToArray();
}
