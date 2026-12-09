using Path031 = FloCurves.V0_3_1.Bezier;
using Path080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class RootExceptionalInputParityTests
{
    [Fact]
    public void BasisRootFilteringDiscardsNonFiniteRootsLikeThePinnedSources()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "root-filter-exception-0.8.0.csv"));
        Assert.Equal("case,nonfinite_start_control,0", Assert.Single(fixture));

        var legacy = Path031.BezierAlgorithms.SolveBasisForT(double.NaN, 0d, 0d, 0d, 1d);
        var current = Path080.BezierAlgorithms.SolveBasisForT(double.NaN, 0d, 0d, 0d, 1d);

        Assert.Empty(legacy);
        Assert.Empty(current);
    }
}
