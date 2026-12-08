using System.Globalization;
using System.Text;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Rust-compatible GraphPath and GraphEdge diagnostic formatting.</summary>
public static class GraphPathDebugFormatting
{
    /// <summary>Formats the graph like the pinned Rust Debug implementation; the point callback supplies Debug-style point text.</summary>
    public static string ToRustDebugString<TPoint, TLabel>(
        this GraphPath<TPoint, TLabel> graph, Func<TPoint, string> formatPoint)
        where TPoint : struct, FloCurves.Geometry.IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(formatPoint);
        var output = new StringBuilder();
        for (var pointIndex = 0; pointIndex < graph.NumPointsInt32; pointIndex++)
        {
            output.Append("\nPoint ").Append(pointIndex.ToString(CultureInfo.InvariantCulture)).Append(':');
            foreach (var edge in graph.EdgesForPointCore(pointIndex))
                output.Append("\n  ").Append(ToRustDebugString(edge, formatPoint));
        }
        return output.ToString();
    }

    /// <summary>Formats one directed graph edge like the pinned Rust Debug implementation.</summary>
    public static string ToRustDebugString<TPoint, TLabel>(
        this GraphEdge<TPoint, TLabel> edge, Func<TPoint, string> formatPoint)
        where TPoint : struct, FloCurves.Geometry.IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(formatPoint);
        var controls = edge.ControlPoints;
        return string.Concat(
            edge.Kind.ToString(), ": ",
            edge.StartPointIndexInt32.ToString(CultureInfo.InvariantCulture), " -> ",
            edge.EndPointIndexInt32.ToString(CultureInfo.InvariantCulture), " (",
            formatPoint(edge.StartPoint), " -> ", formatPoint(edge.EndPoint), " (",
            formatPoint(controls.Control1), ", ", formatPoint(controls.Control2), "))");
    }
}
