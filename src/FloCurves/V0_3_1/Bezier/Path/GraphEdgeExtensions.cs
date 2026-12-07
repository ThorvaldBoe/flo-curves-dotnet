using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Supplemental.V0_3_1.Bezier.Path;

/// <summary>Convenience operations beyond the flo_curves 0.3.1 public API.</summary>
public static class GraphEdgeExtensions
{
    public static GraphEdgeRef Reversed<TPoint, TLabel>(this GraphEdge<TPoint, TLabel> edge)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        where TLabel : struct
        => ((GraphEdgeRef)edge).Reversed();
}
