# flo_curves 0.8.0 Path Contour and Query API Audit

## Baseline and scope

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive declares `roots` 0.0.8. The inspected modules are `bezier/rasterize/{path_contour.rs,path_distance_field.rs}` and `bezier/vectorize/{sampled_contour.rs,column_sampled_contour.rs,distance_field.rs}`. `bezier/mod.rs` publicly exposes both modules; each module re-exports the public items from its child modules.

This inventory covers path-backed scan conversion, its sampled-contour and signed-distance traits and helper values, point containment, and the path-backed signed-distance wrapper. Other concrete distance-field implementations and contour tracing operations are outside this audit.

## Rust public surface

The rasterization exports are `PathContour` and `PathDistanceField`. `PathContour` derives `Clone` only; its fields are private. `from_path<TPath>(Vec<TPath>, ContourSize) -> PathContour` requires `TPath: 'static + BezierPath` and `TPath::Point: Coordinate + Coordinate2D`. It converts every path curve into scalar X/Y curves, drops tiny curves, and applies an even-odd fill rule. `center_path<TPath>(Vec<TPath>, usize) -> (PathContour, TPath::Point)` additionally requires `TPath: BezierPathFactory`; it translates path values and returns the offset to add back to contour coordinates. The type implements both `SampledContour` and `ColumnSampledContour`.

`PathDistanceField` also derives `Clone` only and stores its path contour and marching-parabola field behind `Arc`. `from_path<TPath>(Vec<TPath>, ContourSize) -> PathDistanceField` has the `BezierPath` and coordinate bounds above. `center_path<TPath>(Vec<TPath>, usize) -> (PathDistanceField, TPath::Point)` also requires `BezierPathFactory`. Its `SampledSignedDistanceField` implementation sets `Contour = PathContour`, returns the contour size from `field_size`, delegates `distance_at_point`, and borrows the path contour from `as_contour`.

The vectorization exports used by these APIs are:

| Rust item | Public operations and source traits |
| --- | --- |
| `ContourSize(pub usize, pub usize)` | `width`, `height`; derives `Clone`, `Copy`, `PartialEq`, `Eq`, `Hash`, `Debug`. |
| `ContourPosition(pub usize, pub usize)` | `x`, `y`; derives `Clone`, `Copy`, `PartialEq`, `Eq`, `Hash`, `Debug`. |
| `ContourCell(pub(crate) u8)` | `from_corners`, `is_on_edge`, `merge`, `shift_left`, `is_empty`, `is_full`; derives `Clone`, `Copy`, `PartialEq`, `Eq`, `Hash`, `Debug`. |
| `ContourEdge(pub(crate) usize)` | `is_horizontal`, `is_vertical`, `to_contour_coords`, and generic `to_coords<TCoord>` where `TCoord: Coordinate + Coordinate2D`; derives `Clone`, `Copy`, `PartialEq`, `Eq`, `Hash`, `Debug`. Its constructors and coordinate encoder are crate-private. |
| `BoolSampledContour(pub ContourSize, pub Vec<bool>)` | derives `Clone`, `PartialEq`, `Eq`, `Debug`; public `point_is_inside`. Implements `SampledContour`. |
| `U8SampledContour(pub ContourSize, pub Vec<u8>)` | derives `Clone`, `PartialEq`, `Eq`, `Debug`; its `point_is_inside` is private. Implements `SampledContour`. |
| `SampledContour: Sized` | Required `contour_size` and `intercepts_on_line`; default `edge_cell_iterator` and `rounded_intercepts_on_line`. A blanket implementation forwards these operations for `&T`. |
| `ColumnSampledContour: SampledContour` | Required `intercepts_on_column`; default `rounded_intercepts_on_column`. A blanket implementation forwards the column method for `&T`. |
| `contour_point_is_inside(&impl SampledContour, ContourPosition) -> bool` | Public free function. Checks whether the x sample lies in an ordered row span; x at or beyond width is outside. It does not separately reject y at or beyond height. |

`SampledSignedDistanceField` is the public trait implemented by `PathDistanceField`: it has associated type `Contour: SampledContour`, and requires `field_size`, `distance_at_point(ContourPosition) -> f64`, and `as_contour() -> &Self::Contour`. A blanket implementation forwards these methods for `&T`. `ContourFromDistanceField<'a, TDistanceField>(&'a TDistanceField)` requires `TDistanceField: SampledSignedDistanceField`, derives `Clone`, `Copy`, `PartialEq`, `Eq`, `Hash`, and `Debug`, and implements `SampledContour`. Its borrowed tuple field is public; its sign test is private and treats only distances `< 0.0` as inside. The public `contour_point_is_inside` above is the general individual-sample query over any `SampledContour`.

`merge_overlapping_intercepts`, the `ContourEdge` constructor helpers, and `U8SampledContour::point_is_inside` are not public downstream APIs. They are not counted as missing public operations in C#.

## C# mapping

The `PathContour` mapping is `FloCurves.V0_8_0.Rasterize.PathContour<TPoint>`, constrained by `TPoint : struct, IVectorCoordinate2D<TPoint>`. `FromPath(IEnumerable<IBezierPath<TPoint>>, ContourSize)` corresponds to Rust's generic path constructor; .NET has no `'static` bound and accepts the path interface directly. `CenterPath<TPath>(IReadOnlyList<TPath>, nuint)` uses `IBezierPathFactory<TPath,TPoint>` to match the Rust factory constraint. Built-in path overloads and signed `int` border overloads are conveniences; signed overloads reject negative values. `Size`, `InterceptsOnLine`, `InterceptsOnColumn`, `RoundedInterceptsOnLine`, `RoundedInterceptsOnColumn`, `EdgeCellIterator`, and `Clone` implement the Rust `ColumnSampledContour`/`SampledContour` behavior and derived clone. `Size` is also exposed as a public property where Rust only exposes `contour_size()` through its trait.

`PathDistanceField<TPoint>` maps to `FloCurves.V0_8_0.Rasterize.PathDistanceField<TPoint>` and implements `ISampledSignedDistanceField<PathContour<TPoint>>`. `FromPath`, the generic `CenterPath<TPath>` and `nuint` border, `FieldSize`, `DistanceAtPoint`, and `AsContour` correspond to the Rust constructors and trait methods. Its `Clone()` shares the contour and distance-field objects, matching Rust's `Arc`-backed clone.

The vectorization types map to `FloCurves.V0_8_0.Vectorize`: `ContourSize`, `ContourPosition`, `ContourCell`, `ContourEdge`, `BoolSampledContour`, `U8SampledContour`, `ISampledContour`, and `IColumnSampledContour`. Rust's tuple fields and `width`/`height`/`x`/`y` accessors are represented with named C# properties. Both interface default operations are present, and `IColumnSampledContour` inherits `ISampledContour`. `ContourEdge.ToCoords<TCoord>` has the matching `struct, ICoordinate<TCoord>, ICoordinate2D<TCoord>` bounds and a built-in `Coord2` overload. C# readonly record structs for cells and edges and mutable record structs for positions and sizes provide value equality/hash and generated formatting; Rust derives `Copy`, equality, hash, and debug. The C# representations also expose record deconstruction for the positional value types and convenience `int` constructors.

`SampledSignedDistanceField` maps to `ISampledSignedDistanceField` plus `ISampledSignedDistanceField<TContour>`, with `FieldSize`, `DistanceAtPoint`, and `AsContour`. `ContourFromDistanceField<TDistanceField>` maps to the corresponding C# struct constrained by the non-generic field interface. It implements `ISampledContour`, derives no Rust-style reference lifetime, and exposes a settable `DistanceField` property; its Rust counterpart holds an immutable borrow in a public tuple field. Its structural equality maps Rust's conditional derives, as recorded in `API_DIFFERENCES.md`.

Rust `contour_point_is_inside` maps to `ContourQueries.PointIsInside(ISampledContour, ContourPosition)`. It preserves the x-width check and ordered-span early exit and does not add a y-height check. C# additionally rejects a null contour. `BoolSampledContour.PointIsInside` maps to the Rust public boolean-sample query. `U8SampledContour.PointIsInside` is public in C# although the matching Rust method is private; the C# member is an additional convenience, not a missing Rust API. The public `ContourEdge` constructor and value storage remain non-public in C# as in Rust.

## Coverage and result

The path-contour fixtures and scan behavior are covered by `PathContourV080Tests`, `PathContourChiselParityV080Tests`, `PathContourIntercepts1V080Tests`, `ContourTracingV080Tests`, `InterceptContourTracingV080Tests`, and `PathConcaveFillIrregularV080Tests`. A new exact-source square matrix adds 42 sampled queries spanning outside points, boundary rows, the inclusive left span edge, and exclusive right span edge; the pinned contour query uses half-open `[start,end)` spans and C# matches all rows. Trait defaults, contour edge/cell values, and edge iteration are covered by `RangeContourV080Tests`, `EdgeCellIteratorV080Tests`, `InterceptScanEdgeIteratorV080Tests`, and `RayCastContourV080Tests`. The signed-distance adapter and point-query mapping are covered by `ContourFromDistanceFieldV080Tests`, `PathDistanceFieldV080Tests`, `SampledValueEqualityV080Tests`, and `CenteredPathUsizeV080Tests`.

No missing public path-contour/query symbol or confirmed API behavior gap was found. C# adds the documented `U8SampledContour.PointIsInside` convenience and null validation; the remaining differences are language and value-type adaptations described above. Existing behavior notes, including even-odd filling, center offsets, scan root handling, and source edge cases, remain in `API_DIFFERENCES.md`.
