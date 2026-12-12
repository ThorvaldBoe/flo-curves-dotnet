# flo_curves 0.3.1 path bounds audit

This audit uses the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. It focuses on `src/bezier/path/bounds.rs`, the generic `src/geo/bounding_box.rs` contract it uses, and `tests/bezier/path/bounds.rs`. The path trait methods that forward to these functions are inventoried separately in [API_AUDIT_V031_PATH_FOUNDATION.md](API_AUDIT_V031_PATH_FOUNDATION.md).

## Public Rust surface

`path/bounds.rs` exports two generic functions:

- `path_bounding_box<P: BezierPath, Bounds: BoundingBox<Point=P::Point>>(&P) -> Bounds` converts each path section to a cubic, gets its exact curve bound, and folds the section bounds with `union_bounds`.
- `path_fast_bounding_box<P: BezierPath, Bounds: BoundingBox<Point=P::Point>>(&P) -> Bounds` uses each curve's fast bound (the control-point hull) and folds the same way.

Both return `Bounds::from_min_max(Point::origin(), Point::origin())` when the path has no sections. The generic return lets a caller select any output implementing the public `BoundingBox` trait for the path's point type.

`BoundingBox: Geo + Sized` requires `from_min_max`, `min`, and `max`. Its defaults are `bounds_for_points<IntoIterator<Item=Point>>`, `empty`, `is_empty`, `union_bounds`, and `overlaps`. Empty bounds are represented by coincident corners at the origin; `is_empty` is defined as `min() == max()`, so any zero-area box is also treated as empty during union. `overlaps` compares every coordinate component and includes touching boundaries.

The public `Bounds<Point: Coordinate>` stores its tuple fields privately and derives `Clone`, `Copy`, and `PartialEq`. It implements `Geo` and `BoundingBox`. The pair `(Point, Point)` also implements `BoundingBox` for `Point: Coordinate`; its `min` and `max` accessors normalize the pair componentwise, while `from_min_max` preserves the supplied pair. The `geo` module publicly re-exports these items.

The exact tag has two active tests in `tests/bezier/path/bounds.rs`; both build a radius-4 circle centered at `(5,5)`:

| Rust source test | Asserted behavior | C# coverage |
| --- | --- | --- |
| `circle_path_bounds` | Exact bounds' min and max are each within 0.1 of `(1,1)` and `(9,9)`. | `BezierPathV031Tests.CirclePathTightAndFastBoundsMatchPinnedFixtures` applies the same point-distance tolerance to `Min` and `Max`. |
| `circle_path_fast_bounds` | Fast bounds enclose all four circle extrema, with componentwise `Min <= 1` and `Max >= 9`. | The same C# test checks all four componentwise enclosure assertions. |

The source tests do not exercise generic result selection, empty paths, or multi-section union. Those additional contracts are directly covered in C# by `PathBoundingBoxUnionDispatchTests.V031PathBoundsUseCallerSelectedUnionOperation`, `BezierPathV031Tests.EmptyPathBoundsAreAtTheCoordinateOrigin`, `BezierPathV031Tests.CalculatesExactAndFastBoundsAcrossAllPathSegments`, and `PathBoundsOracleV031Tests.ExactAndFastPathBoundsMatchPinned031Matrix`.

## C# mapping and comparison

The path operations are available through `BezierPath<TPoint>.BoundingBox<TBounds>()` and `FastBoundingBox<TBounds>()`, the matching default methods on `IBezierPath<TPoint>`, and corresponding `TupleBezierPath<TPoint>` methods. No-type-argument overloads return a named `(Min, Max)` pair as a C# convenience; unlike Rust, C# cannot use that tuple directly as the generic `IBoundingBox` result type. The methods and interface constraints require `TBounds : IBoundingBox<TBounds,TPoint>`, mapping the source's associated `Point` equality constraint. A custom bounding-box struct can be selected as `TBounds`.

The C# `IBoundingBox<TSelf,TPoint>` requires static `FromMinMax` and read-only `Min`/`Max`, and provides `Empty`, `FromPoints`, `IsEmpty`, `UnionBounds`, and `Overlaps`. These correspond to the Rust required methods and defaults. `FloCurves.V0_3_1.Geometry.Bounds<TPoint>` is a readonly struct with private storage and public corner properties; it maps the private tuple fields and `Clone`/`Copy`/`PartialEq` value behavior. C# additionally exposes ordinary struct equality and hashing. `TupleBounds<TPoint>` adapts Rust's `(Point,Point)` implementation because a .NET tuple cannot implement the self-typed generic interface.

`BezierPathConversions` aggregates the selected generic curve bounds in source order and calls the selected bounds type's `UnionBounds`; an empty path returns the selected type's origin box. The exact method uses tight cubic extrema, while the fast method uses the control hull. `BezierPathV031Tests` exercises multi-section tight and fast values, the circle bounds, and empty-path origin behavior. `TupleBezierPathV031Tests` covers both path bound methods and generic `Bounds<TPoint>` output. `PathBoundingBoxUnionDispatchTests` verifies custom output-type dispatch through concrete, tuple, and interface paths, including empty results.

No public path-bounds item is missing and no behavior mismatch was found. C# has additional tuple-returning conveniences; the generic contracts, exact/fast selection, union dispatch, and empty-path result match the pinned baseline.

The added source-oracle matrix covers an open path translated and scaled from the existing multi-section test, the same path with reversed traversal, a closed rectangle, and a non-empty degenerate point curve. It compares all four coordinates for exact and fast bounds. Rust 0.3.1 returns `(100,-204)-(150,-185)` exact and `(100,-204)-(150,-180)` fast for both open traversals; the closed rectangle returns `(10,20)-(20,30)` for both; the degenerate curve returns `(7,-3)-(7,-3)` for both. C# matches all values within `1e-10`. The fixture was generated with Rust 1.100.1 from a disposable archive of tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; the tag manifest pins `roots` 0.0.6. Fixture SHA-256: `748A56D67CBE751AB74047A6B3813981C0AA851E17E64C365E89EB9DCF2A09B9`.
