# flo_curves 0.8.0 GraphPath core API audit

## Baseline and scope

This inventory uses the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`), whose embedded source commit is `59e235e20cf1d2de919d257a9eead53f49671128` and whose manifest uses `roots` 0.0.8. It is limited to GraphPath storage, construction, access/traversal, and point/edge/label metadata mutation. Collision, ray algorithms, arithmetic, fill, boolean operations, exterior extraction, and gap healing are covered elsewhere and are not assessed here.

## Types, visibility, and bounds

| Rust type | Contract | C# mapping |
| --- | --- | --- |
| `GraphPath<Point, Label>` | Stores private `Vec<GraphPathPoint<Point,Label>>` plus a private next-path index. Each private point stores its position, outgoing edge records, and sorted/deduplicated incoming-point indices. Each private edge stores label, next-edge index, kind, cubic controls, end-point index, and a lazy bounding box. The public type derives `Clone`; its `Debug` implementation is conditional. `Geo` is implemented for `Point: Coordinate` with no label bound. Its operational inherent impl requires `Point: Coordinate + Coordinate2D` and `Label: Copy`. | `GraphPath<TPoint,TLabel>` is a sealed class with private node/edge storage and `TPoint : struct, IVectorCoordinate2D<TPoint>` at the class boundary. `TLabel` is unconstrained to support reference labels; Rust's per-impl `Copy` bound cannot be expressed equivalently in C#. The class implements `IGeo<TPoint>`. |
| `GraphPathEdgeKind` | Public enum: `Uncategorised`, `Visited`, `Exterior`, `Interior`; derives `Clone + Copy + Debug + PartialEq`. | Same four-valued C# enum. |
| `GraphEdgeRef` | Public opaque handle with crate-visible `usize` start/edge indices and reverse flag; derives `Clone + Copy + Debug + PartialEq + Eq + Hash`. Only public operation is consuming `reversed()`, which toggles direction. | `readonly record struct` with internal indices/constructor and public `Reversed()`. C# record equality/hash correspond to the Rust derives; generated formatting/deconstruction add .NET surface. Indices use checked `int` storage while public graph counts/indices use `nuint`. |
| `GraphEdge<'a, Point, Label>` | Cloneable borrowed graph view. Its inherent metadata accessors include `is_reversed`, `kind`, `start_point_index`, `end_point_index`, and `label`; its curve trait supplies endpoint/control geometry. | `GraphEdge<TPoint,TLabel>` is a class retaining the owning graph and opaque handle. Read-only properties expose direction, kind, label, endpoint indices and positions, and controls. |

`GraphPath::new` creates empty storage. `from_path(&impl BezierPath<Point=Point>, label)` builds a graph from cubic path segments, normalizes anticlockwise input to clockwise, omits source-degenerate segments near the pinned `CLOSE_DISTANCE`, and closes a nonclosed path with a cubic edge. `from_merged_paths<'a, P, PathIter>` takes items `(&'a P, Label)` where `P: BezierPath<Point=Point>` and folds them in iterator order through `merge`. `merge(self, other)` consumes both Rust graph values and appends the other's independent points and edges without collision detection. The C# `FromPath<TPath>` accepts `TPath: IBezierPath<TPoint>`; `FromMergedPaths` accepts an enumerable of interface paths and labels; `Merge` returns a structural copy with the appended graph, leaving both C# input instances usable.

## Access, traversal, and mutation

| Rust method | C# mapping / behavior |
| --- | --- |
| `num_points() -> usize`, `point_position(point_num) -> Point` | `NumPoints : nuint`, `PointPosition(nuint)`. Points are exposed by value; there is no public point-position setter. Invalid Rust indices panic through indexing; C# uses checked conversion and collection indexing. |
| `all_edges()`, `all_edge_refs()` | `AllEdges()`, `AllEdgeRefs()`. Forward edges enumerate by ascending point slot, then outgoing-edge storage order. Rust returns borrowing/opaque iterators; C# exposes an enumerable of graph-backed edge views and a read-only materialized handle list. |
| `edges_for_point(point_num)`, `edge_refs_for_point(point_num)` | `EdgesForPoint(nuint)`, `EdgeRefsForPoint(nuint)`, preserving outgoing edge order for the selected point. |
| `reverse_edges_for_point(point_num)` | `ReverseEdgesForPoint(nuint)` enumerates incoming edges as reversed directed views; incoming point indices are maintained sorted and duplicate-free, then matching source edges are visited in storage order. |
| `get_edge(edge_ref)`, `following_edge_ref(edge_ref)` | `GetEdge`, `FollowingEdgeRef`. The former creates a borrowed/view object. The latter follows a forward edge's recorded continuation; for a reversed view it finds the corresponding incoming edge and keeps reverse direction. |
| `edge_kind`, `edge_label`, `set_edge_kind`, `set_edge_label` | `EdgeKind`, `EdgeLabel`, `SetEdgeKind`, `SetEdgeLabel`. Kind and label setters mutate the referenced stored edge metadata; label mutation is per-edge. |
| `reset_edge_kinds()` | `ResetEdgeKinds()` sets every stored forward edge to `Uncategorised`. |
| `set_edge_kind_connected(edge, kind)` | `SetEdgeKindConnected` marks the connected non-branching run in both directions, stopping at a branch or revisit. This propagates kind only; labels remain unchanged. |

Neither Rust nor C# exposes public setters for graph point positions, stored controls, or edge endpoints through this core surface. C#'s mutable `EdgeData` type is internal; it is not a public member. Rust's reverse-connection recalculation and point/edge storage types are private implementation helpers.

## Coverage and finding

The pinned `graph_path_tests.rs` directly covers simple graph creation/readback, reverse traversal, setting edge kinds, and collision output; the file also contains broader collision/ray cases excluded from this slice. C# `GraphPathV080Tests` covers normalized and empty `FromPath`, reverse traversal and continuation, point/edge access, merge input preservation and insertion order, edge metadata, reset, and connected-run kind propagation. `GraphPathReferenceLabelsV080Tests` verifies reference labels and caller-controlled label copying; `VersionedApiBoundaryTests` checks opaque handle storage and unbounded label parameters. No missing named constructor/accessor/traversal or metadata mutation API was found. The language-shape differences—owned Rust values/borrowed iterators versus C# graph-backed classes and enumerable/read-only-list results, plus the label `Copy` constraint adaptation—are documented above.

## Separate 0.8.0 collision behavior differential

GraphPathV080Tests.NonCollinearParabolaOverlapParameterMatrixMatchesPinnedRustGraphs adds an eight-case A(t) = (t, t^2) overlap family against the published 0.8.0 Rust oracle. The cases include forward and reversed affine parameter ranges and compare the complete ordered graph: point slots, coordinates, edge endpoints, labels, and control points. The fixture provenance and archive checksum are recorded in tests/FloCurves.Tests/Fixtures/Generators/README.md.

## 0.8.0 following-edge traversal oracle

The active upstream `graph_path_tests.rs` has no dedicated `following_edge_ref` assertion. `graph_following_edge_oracle_080.rs` now calls the public method on both a forward edge and a reverse view of a normalized counter-clockwise square, then records the reverse continuation across the closing edge. The C# `CounterClockwiseInputIsReversedAndReverseTraversalCanContinue` test compares direction, start/end point slots, label, and endpoint geometry for all three views against the Rust fixture. Rust 0.8.0 returns forward `0 -> 1`, reverse `0 -> 3`, then reverse-following `3 -> 2`. Generator provenance and the fixture checksum are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.
