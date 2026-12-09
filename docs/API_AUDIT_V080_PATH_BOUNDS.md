# flo_curves 0.8.0 path bounds audit

The baseline is the published `flo_curves-0.8.0.crate` archive with SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Both local archive copies were hash-verified. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`. API declarations below come from the archive; the corresponding Rust bounds tests were read at that exact recorded source commit because Cargo's published archive does not contain a `tests/` directory.

## Public API and behavior

The archive's `src/bezier/path/mod.rs` declares `bounds` private and re-exports `bounds::*`, making these functions public through `bezier::path`:

- `path_bounding_box<P: BezierPath, Bounds: BoundingBox<Point=P::Point>>(&P) -> Bounds` computes exact cubic bounds for each segment and reduces them with `union_bounds`.
- `path_fast_bounding_box<P: BezierPath, Bounds: BoundingBox<Point=P::Point>>(&P) -> Bounds` does the same with each curve's fast control-hull bounds.

Both return `Bounds::from_min_max(Point::origin(), Point::origin())` for an empty path. Their generic result factory supports any `BoundingBox` implementation for the path's point type. In the archive, `reduce` preserves the section order and uses `union_bounds` between adjacent accumulated values.

The published `BoundingBox: Geo + Sized` contract requires `from_min_max`, `min`, and `max`; it provides `bounds_for_points`, `empty`, `is_empty`, `union_bounds`, and componentwise inclusive `overlaps`. Empty bounds are origin-corner bounds. `is_empty` is defined by equal min/max, so any zero-area box has the empty marker semantics during unions. Public `Bounds<Point: Coordinate>` derives `Debug`, `Clone`, `Copy`, and `PartialEq`, and its two tuple fields are public in 0.8.0. It implements both `BoundingBox` and `HasBoundingBox`; `get_bounding_box` can produce any requested bounds type with the same point. The pair `(Point,Point)` also implements `BoundingBox` and normalizes its `min`/`max` accessors componentwise.

At source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `tests/bezier/path/bounds.rs` has two active tests, both building a radius-4 circle centered at `(5,5)`:

| Rust source test | Asserted behavior | C# coverage |
| --- | --- | --- |
| `circle_path_bounds` | Exact bounds' minimum and maximum are each within 0.1 of `(1,1)` and `(9,9)`. | `BezierPathV080Tests.CirclePathBoundsMatchPinnedTightAndFastBounds` checks the same two distances. |
| `circle_path_fast_bounds` | Fast bounds enclose each extremum using componentwise `Min <= 1` and `Max >= 9`. | The same C# test checks all four componentwise inequalities. |

The source tests do not cover generic output selection, empty paths, or multi-segment reduction. Those additional contracts are covered by `PathBoundingBoxUnionDispatchTests.V080PathBoundsUseCallerSelectedUnionOperation`, `BezierPathV080Tests.EmptyPathBoundsAreAtTheCoordinateOrigin`, `BezierPathV080Tests.CalculatesExactAndFastBoundsAcrossAllPathSegments`, and the tuple-backed path tests below.

## C# mapping and coverage

`FloCurves.V0_8_0.Bezier.Path.BezierPath<TPoint>` exposes `BoundingBox<TBounds>()` and `FastBoundingBox<TBounds>()`; the same generic methods are available from `IBezierPath<TPoint>` and `TupleBezierPath<TPoint>`. No-type-argument overloads return a named `(Min, Max)` pair. The generic overloads constrain `TBounds : IBoundingBox<TBounds,TPoint>`, preserving caller-selected output factories. The C# path API does not add separate public `PathBoundingBox` functions; the instance/interface methods expose the same operations.

The shared `IBoundingBox<TSelf,TPoint>` maps `BoundingBox` required methods and defaults. `FloCurves.Geometry.Bounds<TPoint>` is the 0.8.0 public record struct and implements `IBoundingBox` plus `IHasBoundingBox<TPoint>`; its mutable `Min`/`Max` properties match the archive's public tuple fields at the data-access level. C# record equality and hashing are generated value behavior. `TupleBounds<TPoint>` adapts the Rust pair implementation because .NET tuples cannot implement the self-typed generic interface. C# has the additional `FromCorners` constructor helper.

The path-bound implementations convert segments to curves, request exact or fast bounds using the selected `TBounds`, and reduce in source order. Empty paths return the selected type's origin bounds. `BezierPathV080Tests` covers multi-segment exact/fast values, empty paths, and the circle assertions. `TupleBezierPathV080Tests.ConcretePathExposesTraitDefaultsAndGenericFactoryVariants` covers both bound methods on tuple-backed paths, including generic `Bounds<TPoint>` output. `PathBoundingBoxUnionDispatchTests` verifies the selected custom bounds type's union dispatch for concrete, tuple, and interface paths, and verifies empty-path output.

No missing item or behavior gap was found. The exact/fast distinction, generic output factory, empty-path result, tuple-backed behavior, and published 0.8.0 `Bounds` shape are represented. No additional regression or production change was warranted.

## Additional edge-case differential

PathBoundsOracleV080Tests compares exact and fast bounds for seven archive-generated cases: a large-control cubic, horizontal and zero-length cubics, an empty path whose stored start is non-origin, a two-segment path, a translated/scaled cubic near (1,000,000, -2,000,000), and the reverse of the first cubic. The source distinguishes the empty-path origin sentinel from the point bounds of a zero-length curve; both results are pinned. Fixture provenance and checksum are recorded in tests/FloCurves.Tests/Fixtures/Generators/README.md.