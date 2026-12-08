namespace FloCurves.V0_8_0.Bezier;

/// <summary>Sampling and fit settings for the 0.8.0 subdivision-based offset algorithm.</summary>
public readonly struct SubdivisionOffsetOptions
{
    private readonly nuint initialSubdivisions;
    private readonly double minDistance;
    private readonly double maxDistance;
    private readonly double maxError;

    internal nuint InitialSubdivisions => initialSubdivisions;
    internal double MinDistance => minDistance;
    internal double MaxDistance => maxDistance;
    internal double MaxError => maxError;

    public SubdivisionOffsetOptions()
        : this(3, 0.1d, 30d, 1d)
    {
    }

    private SubdivisionOffsetOptions(nuint initialSubdivisions, double minDistance, double maxDistance, double maxError)
        => (this.initialSubdivisions, this.minDistance, this.maxDistance, this.maxError)
            = (initialSubdivisions, minDistance, maxDistance, maxError);

    public SubdivisionOffsetOptions WithInitialSubdivisions(nuint value)
        => new(value, minDistance, maxDistance, maxError);

    public SubdivisionOffsetOptions WithMinDistance(double value)
        => new(initialSubdivisions, value, maxDistance, maxError);

    public SubdivisionOffsetOptions WithMaxDistance(double value)
        => new(initialSubdivisions, minDistance, value, maxError);

    public SubdivisionOffsetOptions WithMaxError(double value)
        => new(initialSubdivisions, minDistance, maxDistance, value);
}
