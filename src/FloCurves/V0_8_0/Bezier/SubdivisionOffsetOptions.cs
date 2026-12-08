namespace FloCurves.V0_8_0.Bezier;

/// <summary>Sampling and fit settings for the 0.8.0 subdivision-based offset algorithm.</summary>
public readonly struct SubdivisionOffsetOptions
{
    private readonly nuint initialSubdivisions;
    private readonly double minDistance;
    private readonly double maxDistance;
    private readonly double maxError;
    private readonly bool initialized;

    internal nuint InitialSubdivisions => initialized ? initialSubdivisions : 3;
    internal double MinDistance => initialized ? minDistance : 0.1d;
    internal double MaxDistance => initialized ? maxDistance : 30d;
    internal double MaxError => initialized ? maxError : 1d;

    public SubdivisionOffsetOptions()
        : this(3, 0.1d, 30d, 1d)
    {
    }

    private SubdivisionOffsetOptions(nuint initialSubdivisions, double minDistance, double maxDistance, double maxError)
        => (this.initialSubdivisions, this.minDistance, this.maxDistance, this.maxError, initialized)
            = (initialSubdivisions, minDistance, maxDistance, maxError, true);

    public SubdivisionOffsetOptions WithInitialSubdivisions(nuint value)
        => new(value, MinDistance, MaxDistance, MaxError);

    public SubdivisionOffsetOptions WithMinDistance(double value)
        => new(InitialSubdivisions, value, MaxDistance, MaxError);

    public SubdivisionOffsetOptions WithMaxDistance(double value)
        => new(InitialSubdivisions, MinDistance, value, MaxError);

    public SubdivisionOffsetOptions WithMaxError(double value)
        => new(InitialSubdivisions, MinDistance, MaxDistance, value);
}
