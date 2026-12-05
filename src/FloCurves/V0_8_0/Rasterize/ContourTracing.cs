using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Marching-squares tracing for sampled contours and signed distance fields.</summary>
public static class ContourTracing
{
    private readonly record struct EdgePair(ContourEdgeSide First, ContourEdgeSide Second);

    public static IReadOnlyList<IReadOnlyList<ContourEdge>> TraceContoursFromSamples(ISampledContour contour)
    {
        ArgumentNullException.ThrowIfNull(contour);
        return TraceContoursFromEdges(contour.EdgeCellIterator(), contour.Size);
    }

    public static IReadOnlyList<IReadOnlyList<ContourEdge>> TraceContoursFromEdges(
        IEnumerable<(ContourPosition Position, ContourCell Cell)> edgeCells, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(edgeCells);
        var cells = edgeCells.ToArray();
        var graph = new Dictionary<int, List<int>>();
        foreach (var (position, cell) in edgeCells)
        foreach (var pair in ConnectedPairs(cell.Value))
        {
            var first = ContourEdge.AtCoordinates(pair.First, size, position).Value;
            var second = ContourEdge.AtCoordinates(pair.Second, size, position).Value;
            AddLink(graph, first, second);
            AddLink(graph, second, first);
        }

        var loops = new List<IReadOnlyList<ContourEdge>>();
        while (graph.Count > 0)
        {
            var firstEdge = graph.First().Key;
            var initialNeighbors = graph[firstEdge];
            if (initialNeighbors.Count == 0) { graph.Remove(firstEdge); continue; }
            var previous = firstEdge;
            var current = initialNeighbors[0];
            graph.Remove(firstEdge);
            var loop = new List<ContourEdge> { new(firstEdge) };
            var guard = 0;
            while (current != firstEdge)
            {
                if (++guard > cells.Length * 2 + 2)
                    throw new InvalidOperationException("Contour edge graph did not close into loops.");
                loop.Add(new ContourEdge(current));
                if (!graph.Remove(current, out var following))
                    throw new InvalidOperationException("Contour edge graph contains an open contour.");
                var next = following.Count > 0 && following[0] != previous
                    ? following[0]
                    : following.Count > 1 ? following[1] : following[0];
                previous = current;
                current = next;
            }
            loop.Add(loop[0]);
            loops.Add(loop);
        }
        return loops;
    }

    public static IReadOnlyList<IReadOnlyList<TCoord>> TraceContoursFromDistanceField<TCoord>(
        ISampledSignedDistanceField<ISampledContour> distanceField)
        where TCoord : ICoordinate2D<TCoord>
    {
        ArgumentNullException.ThrowIfNull(distanceField);
        var size = distanceField.FieldSize;
        var loops = TraceContoursFromSamples(distanceField.AsContour);
        var result = new List<IReadOnlyList<TCoord>>(loops.Count);
        foreach (var edgeLoop in loops)
        {
            var points = new List<TCoord>(edgeLoop.Count);
            var components = new double[2];
            foreach (var edge in edgeLoop)
            {
                var (from, to) = edge.ToContourCoords(size);
                var fromDistance = from.X > 0 && from.Y > 0
                    ? distanceField.DistanceAtPoint(new ContourPosition(from.X - 1, from.Y - 1))
                    : double.MaxValue;
                var toDistance = to.X > 0 && to.Y > 0
                    ? distanceField.DistanceAtPoint(new ContourPosition(to.X - 1, to.Y - 1))
                    : double.MaxValue;
                var position = fromDistance != toDistance
                    ? fromDistance / (fromDistance - toDistance)
                    : 0.5d;
                position = Math.Clamp(position, -1d, 1d);
                var x = (to.X - from.X) * position + from.X;
                var y = (to.Y - from.Y) * position + from.Y;
                components[0] = x;
                components[1] = y;
                points.Add(TCoord.FromComponents(components));
            }
            RemoveOverlappingPoints(points);
            result.Add(points);
        }
        return result;
    }

    public static IReadOnlyList<BezierPath<TPoint>> TracePathsFromDistanceField<TPoint>(
        ISampledSignedDistanceField<ISampledContour> distanceField,
        double accuracy)
        where TPoint : ICoordinate2D<TPoint>
    {
        var paths = new List<BezierPath<TPoint>>();
        foreach (var points in TraceContoursFromDistanceField<TPoint>(distanceField))
        {
            var curves = CurveFitting.FitCurveLoop(points, accuracy);
            if (curves is { Count: > 0 }) paths.Add(BezierPath<TPoint>.FromConnectedCurves(curves));
        }
        return paths;
    }

    private static void AddLink(Dictionary<int, List<int>> graph, int from, int to)
    {
        if (!graph.TryGetValue(from, out var links)) graph[from] = links = new List<int>(2);
        links.Add(to);
    }

    private static IReadOnlyList<EdgePair> ConnectedPairs(byte cell)
    {
        EdgePair Pair(ContourEdgeSide first, ContourEdgeSide second) => new(first, second);
        return cell switch
        {
            0 or 15 => Array.Empty<EdgePair>(),
            1 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Top) },
            2 => new[] { Pair(ContourEdgeSide.Top, ContourEdgeSide.Right) },
            3 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Right) },
            4 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Bottom) },
            5 => new[] { Pair(ContourEdgeSide.Top, ContourEdgeSide.Bottom) },
            6 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Bottom), Pair(ContourEdgeSide.Top, ContourEdgeSide.Right) },
            7 => new[] { Pair(ContourEdgeSide.Bottom, ContourEdgeSide.Right) },
            8 => new[] { Pair(ContourEdgeSide.Bottom, ContourEdgeSide.Right) },
            9 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Top), Pair(ContourEdgeSide.Bottom, ContourEdgeSide.Right) },
            10 => new[] { Pair(ContourEdgeSide.Top, ContourEdgeSide.Bottom) },
            11 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Bottom) },
            12 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Right) },
            13 => new[] { Pair(ContourEdgeSide.Top, ContourEdgeSide.Right) },
            14 => new[] { Pair(ContourEdgeSide.Left, ContourEdgeSide.Top) },
            _ => throw new ArgumentOutOfRangeException(nameof(cell))
        };
    }

    private static void RemoveOverlappingPoints<TPoint>(List<TPoint> points) where TPoint : ICoordinate<TPoint>
    {
        const double minimumDistanceSquared = 0.04d;
        if (points.Count < 2) return;
        var keep = Enumerable.Repeat(true, points.Count).ToArray();
        var previousIndex = 0;
        for (var index = 1; index < points.Count; index++)
        {
            var delta = points[previousIndex] - points[index];
            if (delta.Dot(delta) < minimumDistanceSquared) keep[index] = false;
            else previousIndex = index;
        }
        var filtered = points.Where((_, index) => keep[index]).ToArray();
        points.Clear();
        points.AddRange(filtered);
    }
}
