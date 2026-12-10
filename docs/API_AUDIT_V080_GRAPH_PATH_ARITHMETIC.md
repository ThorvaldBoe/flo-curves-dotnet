# flo_curves 0.8.0 GraphPath Arithmetic API Audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive uses `roots` 0.0.8.

The archive does not contain a `bezier/path/graph_path/arithmetic` submodule. Arithmetic lives in private `bezier/path/arithmetic`; `bezier/path/mod.rs` publicly re-exports `self::arithmetic::*`. The arithmetic module in turn re-exports `ray_cast`, `intersect`, `add`, `sub`, `chain`, `chain_add`, `cut`, and `full_intersect`. This is the public surface compared below. Core GraphPath construction, traversal, collision, and exterior-path extraction are covered by the separate 0.8.0 GraphPath audit.

## Rust free functions and results

The path-to-path free functions return output-factory paths and take borrowed `Vec` inputs; their result vectors own `POut` values. `path_combine` instead consumes its `PathCombine<P>` expression. The 0.8.0 signatures and constraints are:

| Export | Signature and constraints |
| --- | --- |
| `path_add<POut>` | Two vectors of paths whose `Point = POut::Point`, plus accuracy; returns `Vec<POut>`. `POut: BezierPathFactory`, `POut::Point: Coordinate + Coordinate2D`. |
| `path_intersect<POut>` | Same input/output bounds and return type as `path_add`. |
| `path_sub<POut>` | Same input/output bounds and return type as `path_add`. |
| `path_add_chain<POut>` | A vector of path sets, each containing paths whose point type is `POut::Point`; returns `Vec<POut>`. Same output bounds as `path_add`. |
| `path_remove_interior_points<P1,POut>` | `&Vec<P1>` plus accuracy; returns `Vec<POut>`. `P1: BezierPath`, `P1::Point: Coordinate + Coordinate2D`, and `POut: BezierPathFactory<Point=P1::Point>`. |
| `path_remove_overlapped_points<P1,POut>` | Same source and output bounds as `path_remove_interior_points`. |
| `path_combine<P>` | `PathCombine<P>` plus accuracy; returns `Vec<P>`. `P: BezierPathFactory`, `P::Point: Coordinate + Coordinate2D`. |
| `path_cut<POut>` | Two path vectors whose points match `POut::Point`, plus accuracy; returns `PathCut<POut>`. `POut: BezierPathFactory`, `POut::Point: Coordinate + Coordinate2D`. |
| `path_full_intersect<POut>` | Same input/output bounds as `path_cut`; returns `PathIntersection<POut>`. |

`PathCut<P: BezierPathFactory>` has public `interior_path: Vec<P>` and `exterior_path: Vec<P>` fields and no derives. `PathIntersection<P: BezierPathFactory>` has public `intersecting_path: Vec<P>` and `exterior_paths: [Vec<P>; 2]`, and derives `Clone` and `Debug` only. The C# form splits the exterior array into `ExteriorPath1` and `ExteriorPath2` properties.

`PathCombine<P: BezierPath>` requires `P::Point: Coordinate + Coordinate2D`; it derives `Clone` and `Debug` only. Its variants are `Path(Vec<P>)`, `RemoveInteriorPoints(Vec<P>)`, `Add(Vec<PathCombine<P>>)`, `Subtract(Vec<PathCombine<P>>)`, and `Intersect(Vec<PathCombine<P>>)`. `path_combine` returns an input path unchanged for `Path`, removes non-zero-winding interior points for `RemoveInteriorPoints`, performs all adds in one `path_add_chain`, and evaluates `Subtract`/`Intersect` sequentially from the first child. Empty subtract/intersect lists evaluate to an empty path set.

The source's empty-input short circuits are preserved: `path_add`, `path_intersect`, and `path_sub` each return the non-empty operand converted to `POut` when either operand is empty. Thus an empty operand makes intersection and subtraction return the other operand, rather than an empty result. Existing C# tests pin this behavior.

## GraphPath edge classification API

`ray_cast.rs` exports `PathDirection::{Clockwise, Anticlockwise}` and `PathLabel(pub u32)`. `PathDirection` derives `Copy`, `Clone`, `PartialEq`, and `Debug` and implements `From<&P>` for `P: BezierPath` with `P::Point: Coordinate2D`. `PathLabel` derives `Clone`, `Copy`, and `Debug` only; it carries the source path number and has no direction field in 0.8.0.

The specialized `impl<Point: Coordinate + Coordinate2D> GraphPath<Point, PathLabel>` provides these public methods:

| Rust method | Classification rule or result |
| --- | --- |
| `set_edge_kinds_by_ray_casting(FnIsInside)` | Predicate receives `&SmallVec<[i32; 8]>` signed crossing counts, initially two entries and extended for larger path labels. Processes uncategorised edges only; crossing groups at intersections or near endpoints do not mark those hits. |
| `set_exterior_by_adding()` | Even-odd union of the first two path sets. |
| `set_exterior_by_removing_interior_points()` | Non-zero signed winding across the path labels; keeps the outer boundary of a self-intersecting source. |
| `set_exterior_by_intersecting()` | Even-odd interior of both first path sets. |
| `set_exterior_by_subtracting()` | Even-odd interior of path 0 and exterior of path 1. |
| `edge_collision_count(GraphEdgeRef, f64) -> Option<i64>` | Signed crossings on the edge normal ray up to the requested edge parameter; returns `None` if the target parameter is at an intersection or is not found. Coincident-edge order can be ambiguous. |

Ray casting marks its target edge `Visited`, skips already classified edges, groups overlapping collisions, and uses the inside predicate to order those groups consistently when entering or leaving. A transition in the predicate result marks one eligible crossed edge and connected edges `Exterior`; other eligible hits become `Interior`. When the predicate result stays unchanged, every eligible crossed edge and its connected run is set to `Interior`, including a previously exterior edge. In the published consumer build, `test_assert!(edge_kind != Exterior)` is compiled out and does not prevent this update. C# now preserves that release behavior; `PathConcaveFillIrregularV080Tests` covers the multi-hole case that exposed the former conditional guard. The first differing group is point 2, target edge 0, collision group 1: edge 50:0 contributes -1 while the non-zero-winding predicate stays true, so Rust resets that edge to `Interior`; the trace found ten such overwrites. The four exterior helpers are thin predicates over `set_edge_kinds_by_ray_casting`.

## C# mapping

`PathBooleanOperations` maps `path_add`, `path_intersect`, `path_sub`, `path_add_chain`, both cleanup functions, `path_cut`, and `path_full_intersect`. Its built-in forms use `IEnumerable<IBezierPath<TPoint>>` and return `BezierPath<TPoint>` collections. `PathFactoryOperations` supplies caller-selected `TPath` forms constrained by `IBezierPathFactory<TPath,TPoint>` for every operation, including both cut result types. The C# point bound `struct, IVectorCoordinate2D<TPoint>` models the Rust coordinate/copy and 2D requirements. `IEnumerable`/`IReadOnlyList` replace Rust's borrowed `Vec` inputs/outputs without transferring or consuming the caller's collection.

`PathCombination.CombinePaths` maps `path_combine`. Rust's generic enum is represented as an abstract `PathCombine<TPoint>` with the five concrete `PathCombinePaths`, `PathCombineRemoveInterior`, `PathCombineAdd`, `PathCombineSubtract`, and `PathCombineIntersect` variants. Evaluation has both built-in path and caller-selected factory overloads. These C# classes use explicit `Clone` operations and do not add record equality or deconstruction; Rust's enum derives `Clone` and `Debug` but no equality.

The C# results are `PathCutResult<TPoint>` / `PathCutResult<TPath,TPoint>` and `PathFullIntersectionResult<TPoint>` / `PathFullIntersectionResult<TPath,TPoint>`. They expose mutable result properties backed by read-only path lists, rather than Rust's public fields. The cut result has no clone/equality/debug surface, matching the absence of Rust derives. The full-intersection result exposes `Clone`, matching Rust's `Clone`; it does not implement value equality or Rust-style debug formatting. The C# API adds generic `PathCutResult`/`PathFullIntersectionResult` type names to preserve caller-selected factories.

`GraphPathRayCasting` maps all six specialized GraphPath methods as extension methods. Its `SetEdgeKindsByRayCasting` predicate takes `Func<IReadOnlyList<int>, bool>`; `IReadOnlyList<int>` adapts Rust's borrowed small vector. `EdgeCollisionCount` maps `Option<i64>` to nullable `long`. `PathLabel` is a mutable C# struct with a `Number` property. There is no C# 0.8.0 `PathDirection`, matching the archive's direction-free label; direction is specific to the 0.3.1 baseline.

## Version distinctions, coverage, and result

`edge_collision_count` is present in the published 0.8.0 arithmetic module and absent from the pinned 0.3.1 arithmetic source; `VersionedApiBoundaryTests.EdgeCollisionCountIsOnlyExposedByThe080Baseline` pins that boundary. `path_full_intersect` / `PathIntersection` is the 0.8.0 API for returning the overlap plus both exterior remainders. The 0.3.1 GraphPath arithmetic audit covers its own five classifiers and does not claim this 0.8.0 full-intersection result.

Existing coverage includes `PathBooleanV080Tests` for boolean operations, empty-input short circuits, combination expressions, full intersection, and path cleanup; `PathChainAddV080Tests` for multi-set addition; `PathComplicatedArithmeticV080Tests` for self-intersection cleanup; and `PathCutCornersV080Tests` for a cut boundary. `GraphPathV080Tests` and the ray/overlap tests cover graph classification inputs and collision ordering. `VersionedApiBoundaryTests` checks the `PathLabel`, `PathCombine`, `PathCutResult`, `PathFullIntersectionResult`, and `EdgeCollisionCount` copy/equality/version surfaces.

The exact-source test root declares `arithmetic_intersect.rs`, which contains 11 test attributes: 10 active tests and the explicitly ignored `repeatedly_full_intersect_circle_reverse_direction` case (ignored because the pinned Rust implementation currently fails it). The 10 active tests map to the following C# regressions:

| Rust source test | C# regression |
| --- | --- |
| `intersect_two_doughnuts` | `PathIntersectMatchesPinnedTwoDoughnutIntersectionOutput` |
| `full_intersect_two_doughnuts` | `IntersectingTwoDoughnutsMatchesPinnedRustFullIntersectionOutput` |
| `full_intersect_two_partially_overlapping_circles` | `PathFullIntersectSplitsPartiallyOverlappingCircles` |
| `full_intersect_two_non_overlapping_circles` | `PathFullIntersectSeparatesDisjointCirclesIntoTheirSourceRemainders` |
| `full_intersect_interior_circles_1` | `PathFullIntersectReturnsNestedCircleRemainderAsTwoLoops` |
| `full_intersect_interior_circles_2` | `PathFullIntersectAssignsNestedCircleRemainderToSecondInput` |
| `fintersect_two_fully_overlapping_circles` | `PathIntersectReturnsPinnedIdenticalCircle` |
| `full_intersect_two_fully_overlapping_circles` | `PathFullIntersectReturnsIdenticalCircleAsOnlyTheSharedPath` |
| `repeatedly_full_intersect_circle` | `PathFullIntersectRepeatedlyCutsSixteenCircleSlices` |
| `repeatedly_full_intersect_circle_f32_intermediate_representation` | `PathFullIntersectKeepsSixteenSlicesAfterSinglePrecisionRemainderRoundTrips` |

The f32-round-trip regression converts the remaining path start, control points, and endpoints through `f32` after each of 16 cuts and rechecks one-path topology plus the expected inner/outer radii; the C# case also checks radial-edge intersections before each cut. The reverse-direction source test is explicitly ignored because it fails in the pinned Rust implementation; the target's reverse-direction case is additional coverage. No active test in this source file remains unmapped.

The additional ring-plus-crossbar arithmetic differential in `PathBooleanV080Tests.RingCrossbarBooleansAndFullIntersectionMatchPinnedRustAcrossOrderAndWinding` checks `path_add`, `path_intersect`, `path_sub`, and `path_full_intersect` for four operand-order/winding variants. Each result retains ordered path counts, starts, segment counts, and all cubic controls/endpoints. These public arithmetic results expose paths rather than their temporary GraphPath edge kinds; no internal edge-kind claim is made.

The pinned `arithmetic_add.rs` contains 31 active tests and `arithmetic_sub.rs` contains 27 (the `#[test]` declarations in the exact source files are the test-count basis). Both modules are crosswalked function by function below. `PathBooleanV080Tests.RemoveInteriorPointsFillsTheCenterOfNestedLoops` now checks the returned outer circle against the input segments in cyclic or reversed order, including both controls and endpoints within the Rust assertion tolerance of `0.01`.

## Source-test crosswalk: arithmetic_add.rs

All 31 active test functions in the declared 0.8.0 `tests/bezier/path/arithmetic_add.rs` module map to existing C# assertions:

| Active Rust test | C# counterpart |
| --- | --- |
| `add_two_overlapping_circles` | `PathBooleanV080Tests.PathAddKeepsOnlyTheOuterArcsOfOverlappingCircles` |
| `add_two_identical_circles` | `PathBooleanV080Tests.PathAddCollapsesIdenticalCirclesToOneFourSegmentBoundary` |
| `add_two_very_close_circles` | `PathBooleanV080Tests.PathAddMatchesPinnedVeryCloseCircleUnion` |
| `add_two_close_circles` | `PathBooleanV080Tests.PathAddKeepsOneLoopForThePinnedCloseLargeCircles` |
| `add_two_overlapping_circles_via_combination_chain` | `PathBooleanV080Tests.PathCombinationAddsTwoOverlappingCirclesWithPinnedBoundaryCounts` |
| `add_series_of_circles_via_combination_chain` | `PathBooleanV080Tests.PathCombinationAddsFourOverlappingCirclesIntoOneLoop` |
| `add_circle_inside_circle` | `PathBooleanV080Tests.PathAddOfNestedCirclesKeepsOnlyTheOuterBoundary` |
| `add_two_overlapping_circles_further_apart` | `PathBooleanV080Tests.PathAddMatchesPinnedWiderNearTangentCircleOverlap` |
| `add_two_overlapping_circles_with_one_reversed` | `PathBooleanV080Tests.PathAddHandlesOneReversedOverlappingCircle` |
| `add_two_non_overlapping_circles` | `PathBooleanV080Tests.PathAddKeepsDisjointCirclesAsSeparateLoops` |
| `add_two_doughnuts` | `PathBooleanV080Tests.PathAddOfTwoDoughnutsMatchesPinnedRustTopologyAndCoordinates` |
| `remove_interior_from_circle_removes_nothing` | `PathBooleanV080Tests.RemoveInteriorPointsLeavesASingleCircleUnchanged` |
| `remove_interior_for_ring_removes_center` | `PathBooleanV080Tests.RemoveInteriorPointsFillsTheCenterOfNestedLoops` |
| `remove_interior_for_ring_with_crossbar_removes_center` | `PathBooleanV080Tests.RemoveInteriorPointsHealsTheRingAroundAnOverlappingCrossbar` |
| `remove_interior_for_ring_with_offset_crossbar_removes_center_1` | `PathBooleanV080Tests.RemoveInteriorPointsHandlesAnOffsetCrossbarWithoutDuplicateIntersections` |
| `remove_interior_for_ring_with_offset_crossbar_removes_center_2` | `PathBooleanV080Tests.RemoveInteriorPointsHandlesOffsetCrossbarTouchingOuterBoundary` |
| `ring_with_offset_crossbar_ray_casting_issue` | `PathBooleanV080Tests.OffsetCrossbarRayCaseKeepsSixIntersectionsAfterGraphRounding` |
| `remove_interior_for_ring_with_cross_removes_center` | `PathBooleanV080Tests.RemoveInteriorPointsKeepsTheOuterRingAcrossCrossingCrossbars` |
| `remove_overlapped_for_ring_does_not_remove_center` | `PathBooleanV080Tests.RemoveOverlappedPointsPreservesEvenOddNestedLoops` |
| `remove_overlapped_for_ring_with_overlapping_crossbar` | `PathBooleanV080Tests.RemoveOverlappedPointsSplitsRingAndCrossbarIntoFiveLoops` |
| `remove_overlapped_for_ring_with_crossbar_in_space` | `PathBooleanV080Tests.RemoveOverlappedPointsKeepsAFloatingCrossbarAsThreeLoops` |
| `remove_interior_points_basic` | `PathBooleanV080Tests.RemoveInteriorPointsDropsThePinnedConcaveInteriorVertex` |
| `self_collide_is_stable` | `GraphPathV080Tests.SelfCollideDoesNotChangeGraphCountsWhenRepeatedOnPinnedConcavePath` |
| `rectangle_add_graph_path` | `GraphPathV080Tests.CollidingPinnedOverlappingRectanglesProducesTwelveEdges` |
| `rectangle_add` | `PathBooleanV080Tests.PathAddMatchesPinnedOverlappingRectangleBoundaryOrder` |
| `rectangle_add_with_shared_point` | `PathBooleanV080Tests.SharedPointRectangleUnionsMatchAllPinnedWindingVariants` (`firstA` / `secondA`) |
| `rectangle_add_with_shared_point_2` | The same method (`firstB` / `secondB`). |
| `rectangle_add_with_shared_point_3` | The same method (`firstC` / `secondC`). |
| `rectangle_add_with_shared_point_4` | The same method (`firstC` / reversed `secondC`). |
| `rectangle_add_with_shared_point_5` | The same method (reversed `firstC` / `secondC`). |
| `rectangle_add_with_shared_point_6` | The same method (reversed `firstC` / rectangle). |

The `ring_with_offset_crossbar_ray_casting_issue` source test asserts six ray collisions, matched by the C# count assertion. `rectangle_add_graph_path` checks four input edges and twelve collided edges; the C# test adds complete pinned-graph comparison. In `rectangle_add_with_shared_point_4`, source diagnostics print a graph, but the active assertions cover the `PathAdd` output; the shared-point C# matrix checks both `PathAdd` and `PathAddChain` for that case. No active assertion in this module remains unmapped and no behavior mismatch was established.
## Source-test crosswalk: arithmetic_cut.rs

The exact-source 0.8.0 test root declares `arithmetic_cut`; its file contains four active tests and no ignored tests. All four use `path_cut` on square paths and map to existing C# path-cut assertions:

| Active Rust test | Pinned input/assertion intent | C# counterpart and evidence |
| --- | --- | --- |
| `cut_square` | Overlapping squares `(5,5)-(10,10)` and `(7.5,7.5)-(15,15)`; one interior and one exterior result, with four points in the interior. | `PathBooleanV080Tests.PathCutOverlappingSquaresMatchesPinnedRustGeometry` uses the exact inputs and compares both result sets to pinned Rust fixtures; `PathCutSplitsOverlappingRectanglesIntoInteriorAndExteriorLoops` checks the same result counts and segment totals. |
| `cut_square_entirely_interior` | Subject square `(5,5)-(10,10)` lies inside cutter `(2,2)-(15,15)`; no exterior result and one four-point interior path. | `PathBooleanV080Tests.PathCutContainingDisjointAndCenteredSquaresMatchPinnedRustGeometry` uses these exact inputs and compares the interior output and empty exterior output to fixtures. |
| `cut_square_entirely_exterior` | Disjoint square cutter `(20,20)-(15,15)` leaves one four-point exterior subject and no interior result. | The same C# method uses the same disjoint square coordinates and compares both output sets to fixtures. |
| `cut_square_center` | Centered cutter `(6,6)-(9,9)` returns one four-point interior path and two four-point exterior loops. | The same C# method uses the exact centered input and compares both output sets to pinned fixtures; `PathBooleanV080Tests.CenteredCutProducesAnInteriorLoopAndTwoExteriorLoops` adds direct count checks. |

No uncovered assertion or new parity issue was found in this module. `path_cut` and the result's interior/exterior split are 0.8.0-specific; the pinned 0.3.1 API has no path-cut export.
## Source-test crosswalk: arithmetic_sub.rs

All 27 active test functions in the declared 0.8.0 `tests/bezier/path/arithmetic_sub.rs` module map to existing C# behavioral coverage. Rows cite the assertion behavior, not a claim of identical test-framework mechanics:

| Active Rust test | Pinned input/assertion intent | C# counterpart and evidence |
| --- | --- | --- |
| `subtract_circles` | Radius-4 circles at `(5,5)` and `(7,5)`, accuracy `0.01`; one output and two retained arc endpoints on each circle, with two shared points. | `PathBooleanV080Tests.PathSubtractKeepsPinnedOverlappingCircleArcCounts` uses the same geometry and pins the output arc counts. |
| `create_doughnut_1`–`create_doughnut_4` | Concentric radius-4/radius-3.9 circles; all four subject/cutter winding combinations return two loops. | `PathBooleanV080Tests.PathSubtractCreatesADoughnutForAllPinnedCircleWindingCombinations` covers all four winding combinations and two-loop output. |
| `erase_all` | Radius-3.9 subject inside radius-4 cutter returns no paths. | `PathBooleanV080Tests.PathSubtractErasesTheSmallerSubjectCircleInsideTheCutter`. |
| `subtract_from_self_rectangles_1`–`subtract_from_self_rectangles_4` | Coincident square paths with differing subject/cutter winding; each result is empty. | `PathBooleanV080Tests.PathSubtractErasesCoincidentRectanglesAcrossAllWindingCombinations` covers all four winding combinations. |
| `subtract_from_self_rectangles_5`–`subtract_from_self_rectangles_6` | Identical two-contour rectangular sets subtract to empty with the cutter contours in both orders. | `PathBooleanV080Tests.PathSubtractErasesIdenticalMultiContourRectangularRegions` covers both cutter orders. |
| `subtract_from_self_circles` | An identical radius-4 circle subtracts from itself to empty. | `PathBooleanV080Tests.PathSubtractReturnsEmptyForIdenticalCircles`. |
| `cut_corners` | Subtracts the `(4,4)`–`(6,6)` square from the `(1,1)`–`(5,5)` square; one path with the expected ordered corner-cut endpoints. | `PathArithmeticFixturesV080Tests.SubtractCutCornersMatchesPinnedPathAndBoundaryOrder` checks pinned path geometry and boundary order; `PathCutCornersV080Tests.CutCornersPreservesThePinnedSubtractionBoundary` adds the focused boundary case. |
| `subtract_triangle_from_partial_circle_graph` | Uses the pinned partial-circle/triangle curves, checks selected merged-graph edges are non-exterior/interior, and requires one subtraction output. | `PathBooleanV080Tests.PathSubtractKeepsOneLoopForNearCoincidentPartialCircleAndTriangle` uses the same curves and pins the graph edge classification plus single-loop output. |
| `subtract_triangle_from_partial_circle` | Repeats the same partial-circle/triangle subtraction and requires one output path. | Covered by the same `PathSubtractKeepsOneLoopForNearCoincidentPartialCircleAndTriangle` method, which includes the graph and result assertions. |
| `subtract_rect_1_a`, `subtract_rect_1_b` | Alternating rectangle cut with subject span 64–877; each expects three output paths at accuracy `0.1`. | `PathBooleanV080Tests.PathSubtractMatchesPinnedAlternatingRectangleCutCases` includes the matching coordinate span and expected count 3. |
| `subtract_rect_2_a`, `subtract_rect_2_b` | Alternating rectangle cut with subject span 240–700; each expects one output path. | The same parameterized C# method includes the matching span and expected count 1. |
| `subtract_rect_3_a`, `subtract_rect_3_b` | Alternating rectangle cut with subject span 240–877; each expects two output paths. | The same parameterized C# method includes the matching span and expected count 2. |
| `subtract_permutations_1` | Three-loop alternating cut and a four-edge ray-crossing result for the pinned rectangle pair. | `PathBooleanV080Tests.PathSubtractMatchesAllPinnedRectanglePermutationOneCases` exercises cyclic starts and winding directions; its graph/ray checks pin the crossing behavior. |
| `subtract_permutations_2` | Same three-loop result after adding a collinear subject vertex. | `PathBooleanV080Tests.PathSubtractMatchesAllPinnedRectanglePermutationTwoCases` covers the extra vertex across cyclic starts and winding directions. |
| `subtract_center_overlapping` | Plus-shaped subject minus centered square; result has 2 or 4 paths and never creates the center as a fifth path. | `PathBooleanV080Tests.PathSubtractMatchesAllPinnedCenterOverlapPermutations` checks the allowed path counts over its pinned permutations. |
| `subtract_chequerboard` | Subtracts the checkerboard's inner squares and checks ten row and ten column ray crossings. | `PathBooleanV080Tests.PathSubtractMatchesPinnedCheckerboardRayCounts` asserts the same 10-by-10 crossing counts over both winding directions and all start offsets. |
| `subtract_multiple_partial_overlap` | Complex multi-cubic overlap; the selected surviving graph edge must be exterior. | `PathArithmeticFixturesV080Tests.SubtractMultiplePartialOverlapsKeepsThePinnedExteriorEdge` compares the pinned Rust geometry and the selected exterior edge. |

The C# tests add broader winding, permutation, coordinate, geometry, or fixture assertions in several cases. The table does not imply output identity beyond the assertions specifically listed. This reconciles the 27 active source tests; it does not close the two-baseline public API or remaining module inventory.
## Source-test crosswalk: arithmetic_chain_add.rs

All 14 functions in the active 0.8.0 test module map to existing C# assertions:

| Active Rust test | C# counterpart and evidence |
| --- | --- |
| add_two_overlapping_circles | PathChainAddV080Tests.OverlappingCircleChainAddPreservesPinnedBoundaryClassificationCounts; same circle centers, radii, tolerance, endpoint-membership and counts. |
| add_circle_inside_circle | PathBooleanV080Tests.ChainAddOfNestedCirclesKeepsTheOuterBoundary; same concentric radii and one four-segment outer boundary. |
| add_two_overlapping_circles_further_apart | PathBooleanV080Tests.ChainAddPreservesBothBoundariesAtANearTangentCircleOverlap; same centers (5,5) and (12.9,5), radius 4, accuracy 0.01, and endpoint/intersection counts. |
| add_two_overlapping_circles_with_one_reversed | PathChainAddV080Tests.ReversedCircleChainAddPreservesPinnedBoundaryClassificationCounts; same reversed second circle and endpoint assertions. |
| add_two_non_overlapping_circles | PathBooleanV080Tests.ChainAddKeepsSeparatedCirclesAsTwoComponents; same inputs, two four-segment outputs, and circle-membership checks. |
| add_two_doughnuts | PathBooleanV080Tests.ChainAddingTwoDoughnutsProducesFourBoundaryLoops; same inputs and four-loop assertion. The C# case does not use a dedicated Rust-output fixture. |
| remove_interior_points_basic | PathBooleanV080Tests.RemoveInteriorPointsDropsThePinnedConcaveInteriorVertex; same six-vertex polygon and accuracy, returning one five-segment result with the expected points. |
| rectangle_add_graph_path | GraphPathV080Tests.CollidingPinnedOverlappingRectanglesProducesTwelveEdges; same rectangles and 10-point/12-edge graph compared with pinned Rust fixtures. |
| rectangle_add | PathChainAddV080Tests.RectangleAddChainPreservesThePinnedBoundaryOrder; same rectangles and ordered boundary endpoints. |
| rectangle_add_with_shared_point | Case firstA/secondA in PathBooleanV080Tests.SharedPointRectangleUnionsMatchAllPinnedWindingVariants; direct PathAdd and PathAddChain output order. |
| rectangle_add_with_shared_point_2 | Case firstB/secondB in the same method; direct chain call and ordered output. |
| rectangle_add_with_shared_point_3 | Case firstC/secondC in the same method; direct chain call and ordered output. |
| rectangle_add_with_shared_point_5 | Case firstC.Reversed()/secondC in the same method; direct chain call and reversed output order. |
| rectangle_add_with_shared_point_6 | Case firstC.Reversed()/Rectangle(...) in the same method; direct chain call and ordered output. |

The shared-point C# matrix also includes the arithmetic_add.rs _4 variant, which is outside this source file. These source assertions check output boundary starts rather than dedicated CSV oracles; the mapped C# cases use matching ordered-endpoint assertions.

## Source-test crosswalk: arithmetic_complicated_paths.rs

All six functions in the active 0.8.0 test module map to existing C# cleanup tests:

| Active Rust test | C# counterpart and fixture evidence |
| --- | --- |
| remove_interior_points_1 | PathComplicatedArithmeticV080Tests.RemoveInteriorPointsKeepsThePinnedFlowBetweenCurve; same FlowBetween input and nonempty-output assertion. No dedicated output fixture. |
| remove_interior_points_1_without_failing_section | PathComplicatedArithmeticV080Tests.RemoveInteriorPointsKeepsPinnedFlowBetweenCurveWithoutFailingSection; same 55-curve input and ordered output fixture. |
| remove_interior_points_complex_2 | PathComplicatedArithmeticV080Tests.RemoveInteriorPointsComplexTwoMatchesCleanupExteriorAndRepeatedCollision; same 110-cubic input, cleaned output, and graph/repeat-collision fixture. |
| remove_interior_points_complex_2_without_healing | The same C# method and fixture as the preceding test; the fixture captures cleanup, graph stages, and exterior output for both source assertions. |
| remove_interior_points_3 | PathComplicatedArithmeticV080Tests.RemoveInteriorPointsThreeMatchesPinnedCleanupAndExteriorGeometry; compares cleaned paths and exterior geometry and checks the three-path result. |
| remove_interior_points_4 | PathComplicatedArithmeticV080Tests.RemoveInteriorPointsFourMatchesPinnedRustPathOutput; compares source and cleaned curves with a pinned host fixture; C# also checks more geometry than the Rust nonempty/repeated-collision assertions. |

Generator and fixture details are in tests/FloCurves.Tests/Fixtures/Generators/README.md and are covered by the existing versioned C# tests. No behavior gap was found in these 20 tests; their prior gap was crosswalk traceability.
No missing public arithmetic function, result type, or output-factory overload was found. The release-build classification behavior described above was a confirmed gap; the pinned multi-hole oracle now matches after the C# update. The C# differences are the documented extension-method, enum-to-class-hierarchy, result-property, collection, and factory-overload adaptations. The 0.8.0 tests cover the pinned empty-input short circuits and arithmetic outputs, including the ring-crossbar boolean/full-intersection matrix. Recheck this inventory against the published archive before changing these versioned APIs.
