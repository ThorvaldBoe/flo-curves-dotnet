using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class IntersectionRootRetentionV080Tests
{
    [Theory]
    [InlineData(-0.000000000000000040410628481035d, 0.0126298310280606d, -0.100896606408756d, 0.0689539597036461d)]
    [InlineData(-0d, 0.0126298310280606d, -0.100896606408756d, 0.0689539597036461d)]
    [InlineData(-0.0000000002d, 0.0126298310280606d, -0.100896606408756d, 0.0689539597036461d)]
    public void BernsteinSolverRetainsPinnedNearRootForSmallCubicCoefficient(double a, double b, double c, double d)
    {
        const double expectedRoot = 0.754710877053d;
        var polynomialAtExpected = ((a * expectedRoot + b) * expectedRoot + c) * expectedRoot + d;
        Assert.True(Math.Abs(polynomialAtExpected) < 0.001d);

        // Convert f(t) = a*t^3 + b*t^2 + c*t + d to cubic Bernstein control values.
        var start = d;
        var control1 = d + c / 3d;
        var control2 = d + (2d * c / 3d) + b / 3d;
        var end = d + c + b + a;
        var roots = BezierAlgorithms.SolveBasisForT(start, control1, control2, end, 0d);

        Assert.Contains(roots, root => Math.Abs(root - expectedRoot) < 0.01d);
    }
}
