namespace FloCurves.V0_8_0.Bezier;

/// <summary>Sampling and fit settings for the 0.8.0 subdivision-based offset algorithm.</summary>
public readonly record struct SubdivisionOffsetOptions
{
    public nuint InitialSubdivisions { get; init; }
    public double MinDistance { get; init; }
    public double MaxDistance { get; init; }
    public double MaxError { get; init; }

    public SubdivisionOffsetOptions()
        => (InitialSubdivisions, MinDistance, MaxDistance, MaxError) = (3, 0.1d, 30d, 1d);

    public SubdivisionOffsetOptions WithInitialSubdivisions(nuint value) => this with { InitialSubdivisions = value };
    public SubdivisionOffsetOptions WithMinDistance(double value) => this with { MinDistance = value };
    public SubdivisionOffsetOptions WithMaxDistance(double value) => this with { MaxDistance = value };
    public SubdivisionOffsetOptions WithMaxError(double value) => this with { MaxError = value };
}
