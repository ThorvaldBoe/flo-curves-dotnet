# flo_curves 0.3.1 GraphPath ray-collision API audit

## Baseline and exports

The baseline is the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; its manifest pins `roots` 0.0.6. In `src/bezier/path/graph_path/mod.rs`, `ray_collision` is a private child module whose public items are re-exported with `pub use self::ray_collision::*`. `src/bezier/path/mod.rs` then re-exports `graph_path::*`.

The public ray-collision surface from `graph_path/ray_collision.rs` consists of:

| Rust item | Signature and contract | C# mapping |
| --- | --- | --- |
| `GraphPath::ray_collisions<L: Line<Point = Point>>(&self, ray: &L) -> Vec<(GraphRayCollision, f64, f64, Point)>` | Available for `Point: Coordinate + Coordinate2D` and `Label: Copy`. It returns the collision classification, curve parameter, line parameter, and point for each hit. The generic line must expose the same associated point type as the graph. | `GraphPath<TPoint,TLabel>.RayCollisions<TLine>(TLine ray)` requires `TLine : ILine<TLine,TPoint>`. It returns `IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)>`. The endpoint-pair, tuple, and built-in `Line<TPoint>` overloads are C# conveniences over the generic source contract. |
| `GraphRayCollision` | `SingleEdge(GraphEdgeRef)` or `Intersection(GraphEdgeRef)`; derives `Clone + Copy + Debug + PartialEq`. | `readonly record struct GraphRayCollision(GraphEdgeRef Edge, bool IsIntersection)`. `Copy` maps to value semantics; the record adds .NET equality, hashing, formatting, and deconstruction conveniences. |
| `GraphRayCollision::is_intersection(&self) -> bool` | True only for the `Intersection` variant. | `IsIntersection` property. |
| `GraphRayCollision::edge(&self) -> GraphEdgeRef` | Returns the payload edge reference for either variant. | `Edge` property. |

The implementation helper `ray_collisions<Path: RayPath, L: Line>(...)` is `pub(crate)`, and `RayPath` in `src/bezier/path/ray.rs` is also crate-private. Neither is an external API. `GraphPathRayCollisions.cs` contains the C# implementation behind the public partial-class overloads.

`GraphPathRayCasting.cs` separately exposes the C# extension methods `SetExteriorByAdding`, `SetExteriorByRemovingInteriorPoints`, `SetExteriorByIntersecting`, `SetExteriorBySubtracting`, and `SetEdgeKindsByRayCasting`. These consume `RayCollisions` to classify edge kinds; they are not exports from Rust's `graph_path/ray_collision.rs` and are outside this collision-query inventory.

## Hit and ordering behavior

The Rust query intersects each cubic edge with the infinite supporting line through the supplied line points. Its `line_t` is not clipped to `[0,1]`; hits may lie beyond either supplied endpoint. The C# endpoint and tuple overloads retain this source behavior. For ordinary curve intersections, both versions derive `line_t` from the line endpoints. For hits synthesized at the exit from a collinear edge run, Rust calls `Line::pos_for_point`; the C# generic overload forwards `ILine.PosForPoint` for that path. `GenericRayCollisionUsesCustomLineParameterizationForCollinearExits` guards this detail.

The pinned `ray.rs` pipeline screens edges by their signed control-point distances, collects ordinary intersections and transitions into/out of collinear runs, removes hits adjacent to collinear sections, moves collinear hits to the run exit, resolves duplicate or glancing vertex hits, removes tangent hits, tags branch hits, then sorts the result. Collinearity uses `SMALL_DISTANCE = 0.001`; collinear-boundary cleanup uses `CLOSE_DISTANCE = 0.01`. Vertex handling considers curve parameters through 0.1 or from 0.9 and confirms proximity to the vertex within `SMALL_DISTANCE`. Tangent suppression compares normalized ray and curve directions with a `1e-8` tolerance.

An accepted hit is tagged `Intersection` when its normalized curve parameter is at the edge start (`curve_t <= 0`) and that graph point has more than one outgoing edge. Otherwise it is `SingleEdge`. Results sort by partial `LineT` comparison, treating unordered values as equal, then by edge start-point slot and edge slot. The 0.3.1 C# comparator uses the same keys and partial-comparison fallback; it does not use the distinct 0.8.0 overlap-aware or ray-direction-dependent tie rule.

## Source-test crosswalk: tests/bezier/path/rays.rs

The exact 0.3.1 file has 22 active tests and is declared by tests/bezier/path/mod.rs. Its assertion intent maps to the versioned C# cases as follows:

| Active Rust test(s) | C# evidence |
| --- | --- |
| crossing_figure_of_8_intersection_from_inside; crossing_figure_of_8_intersection_from_inside_reversed | GraphPathRayBranchesV031Tests.FigureEightBranchProducesFourHitsFromInsideInEitherDirection. |
| crossing_figure_of_8_intersection_from_inside_nearby | GraphPathRayBranchesV031Tests.FigureEightBranchKeepsEvenHitCountsAcrossPinnedNearbyRayOffsets. |
| crossing_figure_of_8_intersection_collinear | GraphPathRayBranchesV031Tests.CollinearRayAlongFigureEightDiagonalHasNoHits. |
| crossing_figure_of_8_intersection_from_outside | GraphPathRayBranchesV031Tests.RayThroughFigureEightJoinFromOutsideKeepsAnEvenHitCount. |
| crossing_intersection_with_collinear_edge | GraphPathRayBranchesV031Tests.CollinearRayAcrossIntersectingTriangleEdgeKeepsTwoHits. |
| ray_entering_triangle_through_apex_1; ray_entering_triangle_through_apex_2 | GraphPathRayApexV031Tests.RayEnteringTriangleThroughApexKeepsTwoHits; the parameterized C# case checks both pinned start directions. |
| ray_entering_triangle_through_apex_3 | GraphPathRayApexV031Tests.RaysNearTriangleApexKeepTwoHitsAcrossPinnedOffsets. |
| ray_hitting_tangent_at_point | GraphPathRayApexV031Tests.VerticalRayTangentToCurvedTriangleTipProducesNoHits. |
| ray_hitting_intersection_bad | GraphPathRayApexV031Tests.PinnedNearCoincidentCurveRayFixtureFindsOneHitOnEachEdge. |
| ray_hitting_start_and_end_of_line_1 through ray_hitting_start_and_end_of_line_4 | GraphPathRayApexV031Tests.RayAtLineStartAndEndVerticesKeepsTwoHits, over the four source endpoint variations. |
| ray_hitting_start_and_end_of_curve_1; ray_hitting_start_and_end_of_curve_2 | GraphPathRayEndpointV031Tests.RayAtEndpointOfOutwardBowingCurveKeepsTwoHits; RayAtEndpointOfInwardBowingCurveKeepsTwoHits. |
| ray_crossing_and_glancing | GraphPathRayGlancingV031Tests.CrossingThenNearCollinearGlanceHasEvenHitCount. |
| ray_glancing_1; ray_glancing_1_reversed | GraphPathRayGlancingV031Tests.FirstGlancingFixtureKeepsEvenHitCountForEitherPathDirection. |
| ray_glancing_2; ray_glancing_2_reversed | GraphPathRayGlancingV031Tests.SecondGlancingFixtureKeepsEvenHitsWithoutDuplicateHitsPerEdge. |

The 22 source tests are represented by parameterized or fixture-backed C# cases; no distinct uncovered assertion was established in this file-level sweep. Private inline helper tests in src/bezier/path/ray.rs and the broader ray-angle/shape matrices remain separate from this integration-test crosswalk.
## Test coverage and findings

The upstream inline `ray.rs` tests exercise collinear runs, vertex and glancing filtering, branches, and difficult paths before and after self-collision. C# coverage is distributed across `GraphPathV031Tests`, `GraphPathRayApexV031Tests`, `GraphPathRayBranchesV031Tests`, `GraphPathRayEndpointV031Tests`, `GraphPathRayGlancingV031Tests`, `GraphPathRectangleRaysV031Tests`, and `GraphPathTrickyRayV031Tests`. It checks misses, ordered square crossings and line parameters, exact corners, tangent/glancing suppression, collinear boundaries and seams, branch classification, curve endpoints, either path direction, and custom line parameterization. The generic-line regression covers the source-specific `PosForPoint` use at collinear exits.

The public symbols, generic line constraint, result fields, intersection classification, and 0.3.1 ordering contract are represented in C#. No missing public member or confirmed remaining behavior mismatch was found in this bounded audit. `GraphPathRayTupleOracleV031Tests` now compares complete ordered hit tuples against a pinned Rust fixture for square crossings, a diagonal through square vertices, cubic two-hit and tangent cases, and a figure-eight branch, plus the exact convex and concave collinear source geometries. The convex case emits zero hits; the concave run emits two ordered hits. Private helper-stage assertions remain distinct from these public end-to-end fixtures.

The exact-tag inline tests in `src/bezier/path/ray.rs` are private helper tests. `raw_donut_collisions` only prints diagnostics and has no behavioral assertion. The convex and concave collinear tests assert intermediate helper results; their public end-to-end behavior maps to `GraphPathV031Tests.RayCollisionsSuppressesAConvexCollinearBoundary` and `RayCollisionsReportsConcaveCollinearRunExit`, which exercise the full C# pipeline. `concave_collision_breakdown` checks that its two intermediate hits survive each private stage; the public concave-run regression checks the emitted exit hit. The exact convex and concave source geometries now also have complete public `RayCollisions` tuple fixtures: the convex boundary emits zero hits, while the concave run emits two ordered hits. `interior_point_produces_four_collisions` is pinned by `GraphPathRayTupleOracleV031Tests.RepresentativeGraphRayHitsMatchPinnedRust031Tuples`, which reproduces the same polygon, `self_collide(0.01)`, and ray, then compares ordered hit classifications, edge ordinals, parameters, and positions to Rust. The eight-case fixture is byte-identical from Windows and Linux Rust 1.100.1 runs; its SHA-256 is `4914D6D687699315919FE946E993873E7E4434808EEED2B23948E2CA8CE66269`. See generator provenance in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.
