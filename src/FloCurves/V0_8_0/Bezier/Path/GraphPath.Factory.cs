namespace FloCurves.V0_8_0.Bezier.Path;

public sealed partial class GraphPath<TPoint, TLabel>
    where TPoint : struct, FloCurves.Geometry.IVectorCoordinate2D<TPoint>
    where TLabel : struct
{
    public IReadOnlyList<TPath> ExteriorPaths<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => GraphPathExteriorPaths.ExteriorPaths(this)
            .Select(path => TPath.FromPoints(path.StartPoint, path.Segments))
            .ToArray();
}
