# flo_curves 0.8.0 Path Intersection and Point API Audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate` source commit `59e235e20cf1d2de919d257a9eead53f49671128` (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`). `src/bezier/path/mod.rs` re-exports the public functions from `intersection.rs` and `point.rs`. `ray.rs` is a private implementation module; its collision graph types and helpers are not public API.

## Rust public surface

- `path_intersects_line<'a, Path: BezierPath, L: Line<Point=Path::Point>>(&'a Path,&'a L)` returns a lazy iterator of `(section_index, curve_t, line_t)` with `Path::Point: 'a + Coordinate2D`.
- `path_intersects_ray` has the same signature and result iterator. Its docs describe an unbounded ray, but the pinned implementation calls `curve_intersects_line`, so this wrapper actually applies the finite-line cutoff. The executable implementation and tests define the behavior to preserve.
- `path_intersects_path<'a, Path: BezierPath>(&'a Path,&'a Path, accuracy)` returns `Vec<((section_index, curve_t),(section_index, curve_t))>` with `Path::Point: 'a + Coordinate2D`. It checks overlapping section bounds before approximate curve intersection; output order follows nested traversal rather than an ordering guarantee in the API docs.
- `path_closest_point<TPath>(&TPath,&TPath::Point)` requires `TPath: BezierPath` and `TPath::Point: Coordinate + Coordinate2D`; it returns `(section_index, t, Euclidean distance, point)`. For an empty path the initialized result is index 0, `t=0`, `sqrt(f64::MAX)`, and the coordinate origin.
- `path_contains_point<P: BezierPath>(&P,&P::Point) -> bool` requires `P::Point: Coordinate2D`, first rejects points outside path bounds, then sums signed normal crossings along a segment from `max_bounds + (0.01,0.01)` to the query point.

## C# mapping and adaptations

The C# counterparts are `PathAlgorithms.IntersectsLine`, `IntersectsRay`, `IntersectsPath`, `ClosestPoint`, and `ContainsPoint` in `FloCurves.V0_8_0.Bezier.Path`. 2D coordinate constraints are represented by `struct, IVectorCoordinate2D<TPoint>`. Path line/ray operations accept endpoint pairs, tuple lines, and generic `ILine<TSelf,TPoint>` implementations; these are convenience adapters around the source's single `Line<Point=Path::Point>` form. Generic path inputs share a point type, while `IntersectsPath<TPoint>` can accept distinct C# path implementations with that point type.

Rust's `usize` section indices map to C# `nuint`. Rust's `Vec` result for path/path intersections maps to `IReadOnlyList`; its lazy line/ray iterators are also materialized as `IReadOnlyList`, so C# changes deferred enumeration into eager evaluation. Result parameters and the implementation's traversal order are preserved. `ClosestPoint` retains the source empty-path sentinel, including `sqrt(double.MaxValue)` and the origin. Rust `ray.rs` helpers are represented by internal C# collision machinery rather than public APIs.

The ray behavior is intentionally pinned to code rather than the broader function comment: `PathAlgorithms.IntersectsRay` delegates to the same finite-line implementation as `IntersectsLine`. Existing comments and `API_DIFFERENCES.md` record this source-doc mismatch. The unbounded ray routine exists for curve-level operations and is not what the path wrapper calls.

## Existing behavioral QA and audit result

Rust references are `tests/bezier/path/intersection.rs` and `tests/bezier/path/point.rs` at the pinned archive source. C# `Path/BezierPathV080Tests` covers path/line and path/path hit parameters, square and cubic-circle containment including near-edge points, a self-crossing figure eight, a ray collinear with a path edge, and closest-point selection plus the empty-path sentinel. `PathCircleIntersectionFixturesTests.Pinned080PathRayWrapperPreservesFiniteLineImplementation` pins the wrapper cutoff; `TupleLineV080Tests` and related tuple-path tests cover generic line and tuple adapters. Existing tests cover these public operations and their key ordering/endpoint behaviors.

A separate oracle run compiled from the exact published-source commit `59e235e20cf1d2de919d257a9eead53f49671128` uses the Rust `BezierPathBuilder` on an irregular concave outline. It classifies three points in both occupied arms as contained and two points in the notch/outside as not contained; `BezierPathV080Tests.ContainsBothArmsOfAnIrregularConcavePathButExcludesItsNotch` pins those five results.

A second oracle run from the same published-source commit uses two polylines that meet at two vertices shared by adjacent sections. Rust returns four section/parameter pairs (each geometric vertex appears once for each incident section). `BezierPathV080Tests.PathPathIntersectionsRetainBothSidesOfSharedVertexTies` verifies the same multiplicity and parameters within 1e-8 and confirms each reported pair is within the requested 0.01 spatial accuracy. The results are sorted for comparison because the Rust API documents path/path intersections as unordered.

No missing named path intersection, containment, or closest-point API was found. The iterator-to-read-only-list shape and the source ray-doc mismatch are the notable documented adaptations.

Recheck these signatures against the published archive if the versioned path API changes.

An additional exact-source tie oracle targets `path_closest_point` specifically: two adjacent sections that tie at a shared vertex and two geometrically coincident reversed sections both select section 0. The strict-less-than update in the Rust scan preserves the earliest section on an exact squared-distance tie. `PathClosestPointFixturesTests.ClosestPointRetainsFirstSectionForExactDistanceTies` compares index, parameter, distance, and point against the pinned 0.8.0 oracle.