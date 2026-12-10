# flo_curves 0.8.0 GraphPath ray-collision API audit

## Baseline and public contract

The baseline is the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`), whose embedded source commit is `59e235e20cf1d2de919d257a9eead53f49671128` and whose manifest uses `roots` 0.0.8. `graph_path/ray_collision.rs` is a private child module re-exported by `graph_path/mod.rs`.

| Rust item | Signature / contract | C# mapping |
| --- | --- | --- |
| `GraphPath::ray_collisions<L: Line<Point=Point>>(&self, ray: &L) -> Vec<(GraphRayCollision, f64, f64, Point)>` | Available in the `GraphPath<Point,Label>` inherent impl with `Point: Coordinate + Coordinate2D` and `Label: Copy`. `L` is any line whose associated point is `Point`. Each result contains the collision tag, curve parameter, line parameter, and collision position; results are ordered along the ray. | `GraphPath.RayCollisions<TLine>(TLine ray)` requires `TLine: ILine<TLine,TPoint>` and returns an `IReadOnlyList` of named tuples. Endpoint and tuple overloads are C# conveniences. The custom-line overload forwards `PosForPoint` for hits moved to the end of collinear edge runs; ordinary curve-ray intersections derive `LineT` from the endpoint pair, as the pinned Rust helper does. |
| `GraphRayCollision` | Public enum `SingleEdge(GraphEdgeRef)` / `Intersection(GraphEdgeRef)`; derives `Clone + Copy + Debug + PartialEq`. `is_intersection(&self) -> bool` reports the variant; `edge(&self) -> GraphEdgeRef` returns its payload for either variant. | Public readonly record struct `GraphRayCollision(GraphEdgeRef Edge, bool IsIntersection)`. The fields represent the two Rust variants and the same accessors as properties. C# value copying maps `Copy`; generated record equality, hashing, formatting, and deconstruction are additional .NET conveniences. |

The Rust ray helper itself is `pub(crate)`, and the `RayPath` abstraction is declared in a private path module; neither is a public API export. In C#, `GraphPathRayCollisions` is an internal implementation class with private/internal helpers such as `Find`, `Compare`, `EdgesOverlap`, and `CurvesOverlap`, not public entry points. `GraphPathRayCasting` is a separate public extension facade for edge classification and edge-collision counting; its methods are not exports from `ray_collision.rs` and are outside this inventory.

## Ordering and classification behavior

Rust documents the returned list as ordered by position along the ray. Its private `ray_collisions` implementation first combines and filters crossing/collinear hits, moves hits within collinear runs, removes vertex duplicates and tangents, tags branch-start hits, then sorts by partial `LineT`. At positions within `SMALL_DISTANCE`, overlapping edges receive a deterministic tie order by start-point slot and edge slot, adjusted for the earlier edge's normal relative to the ray. Non-overlapping hits at approximately the same position continue to use `LineT`. The C# helper mirrors those stages and comparison rules; its small-list insertion sort reproduces the pinned stable ordering. A result is tagged `Intersection` when its curve parameter is at the edge start (`t <= 0`) and that graph point has more than one outgoing edge; other hits are `SingleEdge`.

## Test coverage and findings

Pinned Rust coverage in `graph_path_tests.rs` and inline `ray.rs` tests exercises rectangle corners and edges, exact vertex hits, crossings, no-hit rays, forward/backward order, convex/concave collinear seams, seams at intersections, branching points, doughnut intersections, tangent/grazing filtering, tiny edges, and coincident rectangles. C# coverage is distributed across `GraphPathV080Tests`, `GraphPathRayApexV080Tests`, `GraphPathRayBranchesV080Tests`, `GraphPathRayEndpointV080Tests`, `GraphPathRayGlancingV080Tests`, `GraphPathRayNaNV080Tests`, `GraphPathRectangleRaysV080Tests`, and `GraphPathTrickyRayV080Tests`. These check hit tags, parameters and order, branches, endpoint/seam filtering, coincident-edge ordering, NaN comparison behavior, and custom `ILine` parameterization for collinear exits. `GraphPathRayOracleV080Tests` compares bit-encoded output tuples for the original four geometries plus 16 rays through the two intersection vertices of overlapping curved circles, covering four directions from both sides. The Windows and Linux oracle files are separate because the pinned implementation yields host-specific edge ordinals and floating-point bits.

The separately declared integration file `tests/bezier/path/rays.rs` at source commit `59e235e20cf1d2de919d257a9eead53f49671128` adds 22 active tests (no ignored tests). Their assertion intent maps as follows:

| Rust test(s) | C# counterpart |
| --- | --- |
| `crossing_figure_of_8_intersection_from_inside` | `GraphPathRayBranchesV080Tests.FigureEightBranchProducesFourHitsForRaysFromInsideInEitherDirection` |
| `crossing_figure_of_8_intersection_from_inside_reversed` | `FigureEightBranchHitCountIsStableWhenTheRightTriangleStartsAtAnotherVertex` |
| `crossing_figure_of_8_intersection_from_inside_nearby` | `FigureEightBranchKeepsEvenHitCountsAcrossNearbyRayOffsets` |
| `crossing_figure_of_8_intersection_collinear` | `CollinearRayAlongFigureEightDiagonalHasNoHits` |
| `crossing_figure_of_8_intersection_from_outside` | `RayThroughFigureEightJoinFromOutsideHasEvenHitCount` |
| `crossing_intersection_with_collinear_edge` | `CollinearRayAcrossIntersectingTriangleEdgeKeepsEvenHitCount` |
| `ray_entering_triangle_through_apex_1`, `_2`, `_3` | `GraphPathRayApexV080Tests.RayEnteringTriangleThroughApexFromRightProducesTwoHits`, `RayEnteringTriangleThroughApexFromLeftProducesTwoHits`, and `RaysNearTriangleApexKeepTwoHits` |
| `ray_hitting_tangent_at_point` | `VerticalRayTangentToCurvedTriangleTipProducesNoHits` |
| `ray_hitting_intersection_bad` | `PinnedNearCoincidentCurveRayReportsOneHitForSecondAndThirdEdges` checks the three `CurveIntersectsRay` counts `2`, `1`, and `1` |
| `ray_hitting_start_and_end_of_line_1` through `_4` | `GraphPathRayEndpointV080Tests.RayAtLineStartAndEndVerticesKeepsTwoHits` with variations 0 through 3 |
| `ray_hitting_start_and_end_of_curve_1`, `_2` | `RayAtEndpointOfOutwardBowingCurveKeepsTwoHits` and `RayAtEndpointOfInwardBowingCurveKeepsTwoHits` |
| `ray_crossing_and_glancing` | `GraphPathRayGlancingV080Tests.CrossingThenNearCollinearGlanceHasEvenHitCount` |
| `ray_glancing_1`, `ray_glancing_1_reversed` | `FirstGlancingFixtureKeepsEvenHitCountForEitherPathDirection` with both `reverse` values |
| `ray_glancing_2`, `ray_glancing_2_reversed` | `SecondGlancingFixtureKeepsEvenHitsWithoutDuplicateHitsPerEdge` with both `reverse` values |

No active assertion in this file exposed an additional behavior gap. Its omission from this focused audit is a source-test documentation gap tracked by FLO-012, not a new parity issue.

The C# enum-to-record mapping, overload conveniences, generic bounds, and observed ordering match the pinned surface. No missing public ray-collision member or confirmed parity gap was found. Ray-classification extensions and broader GraphPath storage/collision APIs remain covered by their separate audits.
