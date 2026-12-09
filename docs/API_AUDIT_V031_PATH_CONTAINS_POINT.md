# flo_curves 0.3.1 path containment audit

## Baseline and public surface

This audit uses tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; its manifest pins `roots` 0.0.6. In `src/bezier/path/mod.rs`, the implementation module is private (`mod point`) and its public items are re-exported with `pub use self::point::*`. The containing `bezier` module declares `pub mod path`, so the function is available as `flo_curves::bezier::path::path_contains_point`.

The sole public item in `point.rs` is:

```rust
pub fn path_contains_point<P: BezierPath>(path: &P, point: &P::Point) -> bool
where P::Point: Coordinate2D
```

It accepts any `BezierPath` implementation whose associated point is two-dimensional. It has no result factory or additional options. The C# counterpart is `FloCurves.V0_3_1.Bezier.Path.PathAlgorithms.ContainsPoint<TPoint>(IBezierPath<TPoint> path, TPoint point)`, constrained by `TPoint : struct, IVectorCoordinate2D<TPoint>`. The C# point is passed by value; the Rust path and point are borrowed. `PathContainsPointWindingV031Tests` calls it through an `IBezierPath<Coord2>` variable, pinning the generic interface call shape.

The `ray` module is private. `path_contains_point` converts path segments to curves and calls its internal sorted ray-collision routine; no public ray-collision type is part of this function's API.

## Behavior and boundary contract

The function first rejects queries strictly outside the path bounding box. Otherwise it casts from `max_bounds + (0.01, 0.01)` to the query point, visits sorted collisions up to that query, and adds `signum(ray_direction · curve_normal)` for each hit. It returns true when the signed total is nonzero. This is an oriented ray-crossing implementation, not a uniform “all boundary points are inside/outside” rule.

The active source tests in `tests/bezier/path/point.rs` are included by `tests/bezier/path/mod.rs`. Their coverage maps as follows:

| Active Rust test | Source assertions | C# coverage |
| --- | --- | --- |
| `simple_path_contains_point` | Two interior queries on the exact cubic square. | `BezierPathV031Tests.ContainsInteriorPointsButExcludesSquareEdgesAndOutsidePoints`. |
| `circle_contains_point` | Four interior queries on a cubic circle. | `ContainsPointsInCubicCircleApproximationAndRejectsExteriorPoints`. |
| `circle_edge_is_inside` | Thirteen points just inside the approximate circle at cardinal directions. | Same C# test, plus the pinned 24-point cubic-circle boundary/normal-offset oracle. |
| `point_on_edge_is_not_in_path` | Bottom and left square-edge midpoints are outside. | The square containment test and `SquareVerticesAndAdjacentBoundaryPointsMatchPinned031RustOracle`. |
| `corner_is_in_path` | Four points just inside the square corners. | Both square containment tests. |
| `points_outside_bounds_are_outside_path` | Five points outside the square bounds are rejected. | The square test repeats two; circle and square boundary tests cover equivalent bounds rejection. |
| `circle_edges_do_not_contain_point` | Two points inside circle bounds but outside the cubic circle. | `ContainsPointsInCubicCircleApproximationAndRejectsExteriorPoints`. |
| `crossing_first_point_leaves_us_outside_circle` | `(1.5, 1.5)` stays outside where the cast meets the circle's repeated path endpoint. | The same C# cubic-circle test includes `(1.5, 1.5)`. |

The C# suite additionally pins six repeated-y ledge queries on an irregular C-shaped polygon in `CShapeRepeatedYLedgedContainmentMatchesPinned031RustOracle`; exact line-cubic controls avoid builder approximation. Its Rust results are `true,true,true,true,true,false`. This is separate from 0.8.0 `PathContour`: that API queries a fitted traced contour, is not exported by 0.3.1, and has different results for the same coordinates.

## Winding differential

The active Rust point tests do not reverse the square's winding. The added `path_contains_point_reverse_winding_oracle_031.rs` reverses the exact cubic segments of the square in `point.rs` and queries the same 14 vertices, edge midpoints, and `1e-9` near-edge points as the forward-winding fixture. The published tag returns the same result for 13 queries, but the exact top-edge midpoint `(5, 8)` changes from inside in the original winding to outside in the reversed winding. The C# interface-typed differential matches all 14 reversed-winding results. This pins the source's boundary behavior without claiming all boundary points share a classification.

The forward-winding oracle still records the known mismatch on this branch: Rust says `(5, 8)` is inside while its C# call returns false. Running `BezierPathV031Tests` yields 19 passed and this one existing failure; the new reversed-winding differential passes 1/1. This audit does not change production code. The forward mismatch is already isolated by the existing square-boundary test and is not introduced by the new fixture.

The reverse fixture was generated with Rust 1.100.1 from a disposable export of the exact tag; the upstream checkout was not modified. Generator, inputs, and fixture SHA-256 `99F007E100B2DF666FAF95992D973D2E7B2E922FE204E80F3031EBF091549E21` are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.
