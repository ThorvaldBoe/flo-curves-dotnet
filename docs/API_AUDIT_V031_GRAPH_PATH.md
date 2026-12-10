# flo_curves 0.3.1 GraphPath API Audit

## Baseline

This audit uses the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. `src/bezier/path/mod.rs` re-exports the public `graph_path` module, which in turn re-exports `edge`, `edge_ref`, `ray_collision`, and `path_collision`. Arithmetic operations are reviewed separately in [the 0.3.1 GraphPath arithmetic audit](API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md).

## Rust public surface

The module exports `GraphPathEdgeKind`, `GraphEdgeRef`, `GraphPath<Point, Label>`, `CollidedGraphPath<Point, Label>`, `GraphEdge<'a, Point, Label>`, and `GraphRayCollision`.

`GraphPathEdgeKind` has `Uncategorised`, `Visited`, `Exterior`, and `Interior` variants, with `Clone`, `Copy`, `Debug`, and `PartialEq`. `GraphEdgeRef` also derives `Clone`, `Copy`, `Debug`, `PartialEq`, `Eq`, and `Hash`; its three indices/direction fields are crate-private, and its only public inherent method is `reversed(self)`.

For `Point: Coordinate + Coordinate2D` and `Label: Copy`, `GraphPath` exposes:

- Construction: `new()`, `from_path(path, label)`, and `from_merged_paths(paths)`.
- Traversal and inspection: `num_points()`, `all_edges()`, `all_edge_refs()`, `edges_for_point(point)`, `edge_refs_for_point(point)`, `reverse_edges_for_point(point)`, `point_position(point)`, `get_edge(edge_ref)`, and `following_edge_ref(edge_ref)`.
- Composition and collision: `merge(graph)`, `collide_or_merge(graph, accuracy)`, `collide(graph, accuracy)`, `round(accuracy)`, and `self_collide(accuracy)`.
- Edge metadata and topology: `set_edge_kind`, `set_edge_label`, `edge_kind`, `edge_label`, `set_edge_kind_connected`, `combine_overlapping_points(accuracy)`, `heal_exterior_gaps()`, `exterior_paths<Factory>()`, and `ray_collisions(line)`.

`CollidedGraphPath` is a cloneable enum with `Collided(GraphPath)` and `Merged(GraphPath)`. `GraphEdge` is a borrowed directed view with public `is_reversed()`, `kind()`, `start_point_index()`, `end_point_index()`, and `label()` methods. It implements `Geo` for `Point: Coordinate` and `BezierCurve` for `Point: Coordinate` and `Label: Copy`. `GraphRayCollision` has `SingleEdge(edge_ref)` and `Intersection(edge_ref)` variants and exposes `is_intersection()` and `edge()`.

The `RayPath` trait and its `GraphPath` implementation are crate-private, so they are not part of the public API inventory.

## C# mapping and adaptations

The versioned C# surface is in `FloCurves.V0_3_1.Bezier.Path`. It includes the four edge-kind values, an opaque `GraphEdgeRef` with public `Reversed()` and an explicit conversion from `GraphEdge`, `GraphPath<TPoint,TLabel>`, `GraphEdge<TPoint,TLabel>`, `GraphPathCollisionResult<TPoint,TLabel>`, and `GraphRayCollision`. `CollidedGraphPath`'s two Rust variants map to `GraphPathCollisionResult.Graph` plus `HadCollisions`; the two alternatives remain distinguishable without changing their owned graph value.

Every public operation listed above has a C# counterpart. Rust `num_points()` is `NumPoints`; generic source path and output-path factory parameters map to `FromPath<TPath>` and `ExteriorPaths<TPath>`. Rust borrowed iterators map to `IEnumerable<T>` or materialized `IReadOnlyList<T>` results. Rust `usize` indices map to `nuint`, with checked conversion at managed-list indexing boundaries. Rust `GraphEdge` is an ephemeral view; C# holds a graph reference in a class-based view and exposes `IGeo<TPoint>`/`IBezierCurve<...>` assignability.

Rust `GraphPath` implements `Geo` with the weaker `Point: Coordinate` bound, while its main inherent API needs 2D coordinates and copyable labels. C# applies `TPoint: struct, IVectorCoordinate2D<TPoint>` at class level and does not impose `Copy` on `TLabel`; it provides label-copy callbacks for cloning graphs containing reference-type labels. `GraphRayCollision`'s enum case is represented by `Edge` plus `IsIntersection`, preserving the source query results while adapting the value shape. Additional debug-formatting methods and graph clone conveniences are C# adapters, not Rust API omissions.

## Audit result and behavioral QA

No missing named public GraphPath symbol was found. Existing behavior coverage is in `GraphPathV031Tests`, `GraphPathRay*V031Tests`, `ExteriorPathOrderV031Tests`, `GraphPathDebugFormattingTests`, and `GraphPathReferenceLabelsV031Tests`; arithmetic behavior is tracked separately. The complete flo_curves suite passed 1,517 tests on Windows after the latest 0.3.1 cubic-cubic collision oracle was added. Linux-native Rust 1.100.1 outputs have now been generated for all 15 curved-collision matrix cases from the exact 0.3.1 tag; seven host-specific fixture files capture only floating-point coordinate shifts (maximum `2.1e-14`), while graph slot/edge structure and order match. The focused Linux C# differential passes all 15 cases. Fixture hashes and container provenance are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

The curved-collision differential matrix now also covers a cubic arch tangent to a straight boundary in both operand orders. These pinned 0.3.1 cases compare complete ordered graph and edge metadata; both pass in `GraphPathV031Tests`.

The broader curved-collision source-to-test map is `GraphPathV031Tests.CurvedPathCollisionsMatchPinnedRust031Graph`: its 15 fixture-backed cases cover cubic/line crossings and tangency, two-crossing and single-crossing cubic pairs, cubic/cubic tangency, tangent and coincident circles, and reversed operand order. The shared oracle assertion checks point-slot order/coordinates and each ordered outgoing edge's endpoints, label, controls, and following-edge reference, then checks edge kinds and graph-link consistency. Exact generator inputs, per-fixture hashes, and roots 0.0.6 provenance are recorded in the matching 0.3.1 curved-collision section of `tests/FloCurves.Tests/Fixtures/Generators/README.md`; this audit found no additional non-duplicate case to add.

The seeded merge-distribution check now includes a second dense 230-path input that exercises 55 merged start slots (maximum fan-in 8), in addition to the existing 215-path input (maximum fan-in 6). Both compare the complete graph and successor links against Rust 0.3.1. The focused C# differential passes 2/2 on Windows and the full .NET 8 Release suites pass 1,713/1,713 on Windows and Linux. Details, seed, host comparison, and hashes are in the [GraphPath merge distribution audit](API_AUDIT_V031_GRAPH_PATH_MERGE_DISTRIBUTION.md).

`GraphPath::collide` returns a `GraphPath`, not collision-parameter tuples; the parameters are consumed while splitting edges and are not observable fields of its result. The direct parameter contract belongs to `curve_intersects_curve_clip` and is covered separately by `CurveCurveClipRustOracleTests.MatchesPinned031RustIntersectionParameters` and `CurveCurveClipCorpusRustOracleTests`. Thus the 15-case GraphPath fixture compares every observable graph result, while the separate curve-clip fixtures compare ordered parameter pairs and evaluated-point accuracy. No additional GraphPath fixture can expose raw internal parameters without duplicating the separate API test.

The scale/translation extension to the curved-collision matrix is documented in the [GraphPath affine scale audit](API_AUDIT_V031_GRAPH_PATH_AFFINE_SCALE.md).

Recheck this inventory against the exact tag whenever the target API changes. This bounded audit does not establish numerical or behavioral parity for every collision topology.

### Curved collision at an existing path vertex

The follow-up `GraphPathV031CurvedVertexCollisionTests.CubicCrossingAtExistingPolygonVertexMatchesPinnedRustGraph` adds a topology not represented by the 15-case curved matrix: a closed cubic arch crosses a closed multi-edge path at an existing polygon vertex `(5, 7.5)` and again in the interior of a different polygon edge. The exact 0.3.1 Rust result has eight point slots and ten directed edges. The differential checks every point slot, each ordered edge endpoint/label/control set, canonical following-edge index, and uncategorised edge kind. Its fixture was generated from tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, whose manifest pins roots 0.0.6; the focused Windows test passes. The tag's active GraphPath integration tests cover rectangular collisions, shared/pre-subdivided vertices, and circle collision, but do not combine a curved interior edge hit with an existing vertex on the other path. This closes that specific gap; it does not imply every multi-segment curved topology is covered.
