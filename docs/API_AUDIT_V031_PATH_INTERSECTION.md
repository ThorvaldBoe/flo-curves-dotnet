# flo_curves 0.3.1 path intersection and containment audit

This audit compares the exact flo_curves `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, focusing on `src/bezier/path/{intersection.rs,point.rs,ray.rs}`, `src/bezier/path/mod.rs`, and the matching path tests.

## Public exports

`path/mod.rs` keeps `ray` private and re-exports `intersection::*` and `point::*`. The public functions in scope are:

- `path_intersects_line<'a, Path: BezierPath, L: Line<Point=Path::Point>>(&'a Path, &'a L) -> impl 'a + Iterator<Item=(usize,f64,f64)>`, with `Path::Point: 'a + Coordinate2D`. It yields `(segment_index, curve_t, line_t)` while traversing path segments in order and preserving each curve-line routine's hit order.
- `path_intersects_ray` has the same signature/result. Its docs say hits need only lie in the forward ray direction, but its implementation calls `curve_intersects_line`, which filters `line_t` to `[0,1]`. Thus the pinned implementation clips to the finite supplied segment. This behavior was verified by a disposable harness extracted from tag `0.3.1`: for a vertical line path at x=2, `(0,0)->(3,0)` gives `[(0, 0.49996249906269086, 0.6666666666666666)]`, while `(0,0)->(1,0)` gives `[]`.
- `path_intersects_path<'a, Path: BezierPath>(&'a Path, &'a Path, accuracy: f64) -> Vec<((usize,f64),(usize,f64))>`, with `Path::Point: 'a + Coordinate2D`. It checks section bounding-box overlap, visits first-path sections in order then second-path sections in order, and appends the curve-clip results. Although its comments call results unordered, the implementation has this observable nested traversal order. Both inputs share the same Rust concrete `Path` type parameter.
- `path_contains_point<P: BezierPath>(&P, &P::Point) -> bool`, with `P::Point: Coordinate2D`. It rejects points outside the exact path bounds, casts from `max_bounds + (0.01,0.01)` toward the query point, consumes internally sorted ray collisions up to the query, and sums signed ray/normal dot-product directions; a nonzero sum is inside.

`ray.rs` exposes no public module items: `RayPath`, `ray_collisions`, and its collision helpers are `pub(crate)` or private. `point.rs` uses that machinery internally. The `GraphPath::ray_collisions` method is a separate public graph API and outside this audit.

## C# mapping and coverage

The public counterparts are `FloCurves.V0_3_1.Bezier.Path.PathAlgorithms.IntersectsLine`, `IntersectsRay`, `IntersectsPath`, and `ContainsPoint`. C# returns eager `IReadOnlyList` results with `nuint` segment indices; the Rust line/ray functions return lazy iterators and use `usize`. C# adds start/end, tuple, and custom `ILine<TSelf,TPoint>` overloads for line/ray queries. Its `IntersectsPath` can accept different path implementations sharing a point type, while Rust's function requires the same concrete path type. These are type-system/API-shape adaptations, not omissions.

The exact-tag `tests/bezier/path/intersection.rs` covers awkward vertical and nearly vertical path-line hits, angular hit/no-hit sweeps, and two circle-path intersections with positional accuracy checks. `tests/bezier/path/point.rs` covers polygon and cubic-circle containment, near-boundary points, exact edges, and outside points. Those behaviors are represented in `BezierPathIntersectionV031Tests` and `BezierPathV031Tests`. The Rust integration tests do not call `path_intersects_ray`; C# had no direct coverage for it either. The focused regression pins the observed finite-segment filtering from an isolated tag-archive Rust run.

The exact 0.3.1 tag has no `PathContour`, rasterize module, or contour `PointIsInside` API. Its corresponding path query is `path_contains_point`, mapped by C# to `PathAlgorithms.ContainsPoint`. C# also exposes `FloCurves.V0_3_1.Rasterize.PathContour`, but that type is a later-version adapter over the 0.8.0 rasterizer, not a 0.3.1 Rust symbol. The repeated-y C-shape oracle pins `path_contains_point` at six y=20/y=80 ledge coordinates. Rust 0.3.1 returns `true,true,true,true,true,false`; the 0.8.0 `PathContour` query on the fitted concave-fill output returns `true,false,false,true,true,false`. These are not parity failures: the 0.3.1 API queries the input path directly, while the 0.8.0 query samples the fitted fill contour, and their boundary behavior differs.

No public item is missing and no C# parity mismatch was found. The one source finding is the `path_intersects_ray` documentation/implementation discrepancy above; C# currently matches the pinned implementation. No production code changed.
