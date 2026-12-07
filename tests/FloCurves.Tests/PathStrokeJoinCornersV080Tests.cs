using System.Reflection;
using FloCurves;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathStrokeJoinCornersV080Tests
{
    [Fact]
    public void BevelJoinAtNinetyDegreesKeepsThePinnedEndpoints()
    {
        var corner = InvokeJoin("BevelJoin", new Coord2(2.5d, 2.5d),
            (new Coord2(2d, 2d), new Coord2(1d, 2d)),
            (new Coord2(3d, 3d), new Coord2(3d, 2d)), 20d);

        AssertEndpoints(corner, new Coord2(2d, 2d), new Coord2(3d, 3d));
    }

    [Fact]
    public void RoundJoinAtNinetyDegreesKeepsThePinnedEndpoints()
    {
        var corner = InvokeJoin("RoundJoin", new Coord2(2.5d, 2d),
            (new Coord2(2d, 2d), new Coord2(1d, 2d)),
            (new Coord2(3d, 2.5d), new Coord2(3d, 2.5d)), 20d);

        AssertEndpoints(corner, new Coord2(2d, 2d), new Coord2(3d, 2.5d));
    }

    [Fact]
    public void RoundJoinAtOneHundredEightyDegreesKeepsThePinnedEndpoints()
    {
        var corner = InvokeJoin("RoundJoin", new Coord2(2d, 2.5d),
            (new Coord2(2d, 2d), new Coord2(1d, 2d)),
            (new Coord2(2d, 3d), new Coord2(1d, 3d)), 20d);

        AssertEndpoints(corner, new Coord2(2d, 2d), new Coord2(2d, 3d));
    }

    private static IReadOnlyList<Curve<Coord2>> InvokeJoin(string methodName, Coord2 center,
        (Coord2 Point, Coord2 Direction) start, (Coord2 Point, Coord2 Direction) end, double limit)
    {
        var method = typeof(PathStroking).GetMethod(methodName,
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"Pinned join method {methodName} was not found.");
        var closedMethod = method.MakeGenericMethod(typeof(Coord2));
        return Assert.IsAssignableFrom<IReadOnlyList<Curve<Coord2>>>(
            closedMethod.Invoke(null, [center, start, end, limit]));
    }

    private static void AssertEndpoints(IReadOnlyList<Curve<Coord2>> corner, Coord2 start, Coord2 end)
    {
        var last = Assert.Single(corner);
        Assert.InRange(last.StartPoint.DistanceTo(start), 0d, 0.01d);
        Assert.InRange(last.EndPoint.DistanceTo(end), 0d, 0.01d);
    }
}
