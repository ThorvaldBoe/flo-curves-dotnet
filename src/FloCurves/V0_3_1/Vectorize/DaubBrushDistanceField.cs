using FloCurves.V0_3_1.Geometry;
using V080ColumnContour = FloCurves.V0_8_0.Vectorize.IColumnSampledContour;
using V080DistanceField = FloCurves.V0_8_0.Vectorize.ISampledSignedDistanceField<FloCurves.V0_8_0.Vectorize.IColumnSampledContour>;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A signed-distance field formed by taking the union of placed brush daubs.</summary>
public sealed class DaubBrushDistanceField<TDaub> : IColumnSampledContour, ISampledSignedDistanceField<DaubBrushDistanceField<TDaub>>
    where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
{
    private readonly FloCurves.V0_8_0.Vectorize.DaubBrushDistanceField<FieldAdapter> implementation;

    private DaubBrushDistanceField(FloCurves.V0_8_0.Vectorize.DaubBrushDistanceField<FieldAdapter> implementation)
        => this.implementation = implementation;

    public static DaubBrushDistanceField<TDaub> FromDaubs(IEnumerable<(TDaub Daub, ContourPosition Position)> daubs)
    {
        ArgumentNullException.ThrowIfNull(daubs);
        var adapted = daubs.Select(item => (
            new FieldAdapter(item.Daub),
            VectorizeAdapters.ToV080(item.Position)));
        return new DaubBrushDistanceField<TDaub>(
            FloCurves.V0_8_0.Vectorize.DaubBrushDistanceField<FieldAdapter>.FromDaubs(adapted));
    }

    public ContourSize Size => VectorizeAdapters.FromV080(implementation.Size);
    public ContourSize FieldSize => Size;
    public DaubBrushDistanceField<TDaub> AsContour => this;
    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(VectorizeAdapters.ToV080(position));
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnColumn(x));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnColumn(x));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (VectorizeAdapters.FromV080(item.Position), new ContourCell(item.Cell.Value)));

    private sealed class FieldAdapter(TDaub source) : V080DistanceField
    {
        public FloCurves.V0_8_0.Vectorize.ContourSize FieldSize => VectorizeAdapters.ToV080(source.FieldSize);
        public double DistanceAtPoint(FloCurves.V0_8_0.Vectorize.ContourPosition position)
            => source.DistanceAtPoint(VectorizeAdapters.FromV080(position));
        public V080ColumnContour AsContour => (V080ColumnContour)VectorizeAdapters.ToV080(source.AsContour);
    }
}
