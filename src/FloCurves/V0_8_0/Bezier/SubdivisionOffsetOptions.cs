namespace FloCurves.V0_8_0.Bezier;

/// <summary>Sampling and fit settings for the 0.8.0 subdivision-based offset algorithm.</summary>
public sealed record SubdivisionOffsetOptions
{
    public nuint InitialSubdivisions { get; init; } = 3;
    public double MinDistance { get; init; } = 0.1d;
    public double MaxDistance { get; init; } = 30d;
    public double MaxError { get; init; } = 1d;

    public SubdivisionOffsetOptions WithInitialSubdivisions(nuint value) => this with { InitialSubdivisions = value };
    public SubdivisionOffsetOptions WithMinDistance(double value) => this with { MinDistance = value };
    public SubdivisionOffsetOptions WithMaxDistance(double value) => this with { MaxDistance = value };
    public SubdivisionOffsetOptions WithMaxError(double value) => this with { MaxError = value };
}
