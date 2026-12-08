using System.Numerics;
using FloCurves.Geometry;

namespace FloCurves.Internal;

internal readonly record struct ScalarCoordinate(double Value) : ICoordinate<ScalarCoordinate>
{
    public static nuint ComponentCount => (nuint)1;
    public static ScalarCoordinate Origin => new(0d);
    public double GetComponent(nuint index) => index == 0 ? Value : throw new ArgumentOutOfRangeException(nameof(index));
    public double GetComponent(int index) => index == 0 ? Value : throw new ArgumentOutOfRangeException(nameof(index));
    public static ScalarCoordinate FromComponents(ReadOnlySpan<double> components) => new(components[0]);
    public static ScalarCoordinate FromBiggestComponents(ScalarCoordinate first, ScalarCoordinate second) => new(first.Value > second.Value ? first.Value : second.Value);
    public static ScalarCoordinate FromSmallestComponents(ScalarCoordinate first, ScalarCoordinate second) => new(first.Value < second.Value ? first.Value : second.Value);
    public static ScalarCoordinate operator +(ScalarCoordinate first, ScalarCoordinate second) => new(first.Value + second.Value);
    public static ScalarCoordinate operator -(ScalarCoordinate first, ScalarCoordinate second) => new(first.Value - second.Value);
    public static ScalarCoordinate operator *(ScalarCoordinate point, double scale) => new(point.Value * scale);
}

internal static class CubicBezierSearch
{
    internal static IReadOnlyList<double> SearchBounds4<TPoint>(
        double minSize, TPoint w1, TPoint w2, TPoint w3, TPoint w4, Func<TPoint, TPoint, bool> match)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var minSizeSquared = minSize * minSize;
        var pending = new Stack<(TPoint W1, TPoint W2, TPoint W3, TPoint W4, double MinT, double MaxT)>();
        var result = new List<double>();
        pending.Push((w1, w2, w3, w4, 0d, 1d));

        while (pending.TryPop(out var section))
        {
            var midpoint = (section.MinT + section.MaxT) / 2d;
            var split = CubicBezierCore.Subdivide4(0.5d, section.W1, section.W2, section.W3, section.W4);
            var leftBounds = CubicBezierGeometry.BoundingBox4(split.Left.Start, split.Left.Control1, split.Left.Control2, split.Left.End);
            var rightBounds = CubicBezierGeometry.BoundingBox4(split.Right.Start, split.Right.Control1, split.Right.Control2, split.Right.End);

            if (match(leftBounds.Min, leftBounds.Max))
            {
                var difference = leftBounds.Min - leftBounds.Max;
                if (difference.Dot(difference) <= minSizeSquared)
                    result.Add((section.MinT + midpoint) / 2d);
                else
                    pending.Push((split.Left.Start, split.Left.Control1, split.Left.Control2, split.Left.End, section.MinT, midpoint));
            }

            if (match(rightBounds.Min, rightBounds.Max))
            {
                var difference = rightBounds.Min - rightBounds.Max;
                if (difference.Dot(difference) <= minSizeSquared)
                    result.Add((midpoint + section.MaxT) / 2d);
                else
                    pending.Push((split.Right.Start, split.Right.Control1, split.Right.Control2, split.Right.End, midpoint, section.MaxT));
            }
        }

        return result;
    }

    internal static IReadOnlyList<double> SearchBounds4(
        double minSize, double w1, double w2, double w3, double w4, Func<double, double, bool> match)
    {
        var results = SearchBounds4(minSize, new ScalarCoordinate(w1), new ScalarCoordinate(w2), new ScalarCoordinate(w3), new ScalarCoordinate(w4),
            (min, max) => match(min.Value, max.Value));
        return results;
    }
}
