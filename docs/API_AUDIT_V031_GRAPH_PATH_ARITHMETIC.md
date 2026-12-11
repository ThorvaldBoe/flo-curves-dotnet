# flo_curves 0.3.1 GraphPath Arithmetic API Audit

## Baseline

This audit uses the upstream `0.3.1` tag at commit `fccd933942532562557be2a61a706ebc0a1f1888`. The inspected source is `src/bezier/path/arithmetic/{mod.rs,arithmetic.rs,add.rs,intersect.rs,sub.rs}`. It is limited to arithmetic methods implemented on `GraphPath<Point, PathLabel>`; free path-combination functions are covered by the separate boolean/arithmetic port surface.

## Rust public surface

The `arithmetic` module re-exports its child modules. The graph-specific public types are `PathDirection` and `PathLabel(pub u32, PathDirection)`. `GraphPath<Point, PathLabel>` exposes:

- `set_edge_kinds_by_ray_casting`, with a callback over signed crossing counts grouped by source path number (`SmallVec<[i32; 8]>`).
- `set_exterior_by_adding`.
- `set_exterior_by_removing_interior_points`.
- `set_exterior_by_intersecting`.
- `set_exterior_by_subtracting`.

`edge_collision_count` is not present in this tag; it is a 0.8.0 addition and must remain version-specific.

## C# mapping and behavior review

The matching implementation is in `FloCurves.V0_3_1.Bezier.Path.GraphPathRayCasting`. It exposes all five methods as extension methods, with the four named exterior classifiers delegating to `SetEdgeKindsByRayCasting`. Rust's `SmallVec<[i32; 8]>` callback is represented as `Func<IReadOnlyList<int>, bool>`; the port supports path numbers beyond the two usual operands by extending the crossing-count list. Direction-aware signed crossings use the 0.3.1 `PathLabel.Direction` value. No public GraphPath arithmetic method is missing from the C# surface, and no confirmed behavioral mismatch was found in this bounded audit.

The C# shape is adapted rather than identical: Rust methods are inherent methods on a specialized `GraphPath` implementation, while C# exposes extension methods; Rust passes a borrowed small vector to the predicate, while C# passes a read-only list interface. These differences preserve the relevant operations but not the exact host-language type surface.

## Existing behavioral QA

The Rust tests remain the behavioral oracle for future changes. The C# suite already includes pinned-output checks for boolean union, intersection, and subtraction; nested and self-intersecting contour cleanup; mixed input winding; ray-hit counts and topology; and exterior-path continuity. Relevant cases include `OverlappingRectanglesProducePinnedUnionIntersectionAndDifferenceContours`, `UnionNormalizesMixedInputWindingUsingEachSourceDirection`, `RemoveInteriorPointsUsesNonZeroWindingForNestedContours`, `OffsetCrossbarGraphRetainsAllSixPinnedRayHits`, and the cases in `PathComplicatedArithmeticV031Tests` that compare pinned 0.3.1 geometry and graph topology. Continue to compare ordered geometry, edge kinds, labels, and path direction against the exact tag when extending the port.

## Source-test crosswalk: `tests/bezier/path/arithmetic_add.rs`

The exact 0.3.1 file has 27 active `#[test]` functions. The following table maps each source test to C# assertion intent; a single C# method may combine closely related source cases.

| Active Rust test | C# test mapping |
| --- | --- |
| `add_two_overlapping_circles` | `PathBooleanV031Tests.OverlappingCircleUnionKeepsOnlyTheSourceCircleArcs` |
| `add_two_overlapping_circles_via_combination_chain` | `PathBooleanV031Tests.RecursiveCombinationAddsThePinnedOverlappingCircles` |
| `add_series_of_circles_via_combination_chain` | `PathBooleanV031Tests.RecursiveCombinationAddsThePinnedFourCircleSeries` |
| `add_circle_inside_circle`; `add_two_non_overlapping_circles` | `PathBooleanV031Tests.CircleUnionHandlesNestedAndDisjointInputs` |
| `add_two_overlapping_circles_further_apart` | `PathBooleanV031Tests.WidelySeparatedOverlappingCircleUnionKeepsPinnedArcCounts` |
| `add_two_overlapping_circles_with_one_reversed` | `PathBooleanV031Tests.OverlappingCircleUnionWithOneReversedKeepsPinnedArcCounts` |
| `add_two_doughnuts` | `PathBooleanV031Tests.DirectPathAddMatchesPinnedOracleForTwoDoughnuts`; `PathAddChainMatchesPinnedOracleForTwoDoughnuts` |
| `remove_interior_from_circle_removes_nothing` | `PathBooleanV031Tests.RemoveInteriorPointsPreservesAnIsolatedCircle` |
| `remove_interior_for_ring_removes_center` | `PathBooleanV031Tests.RemoveInteriorPointsRemovesTheCenterOfARing` |
| `remove_interior_for_ring_with_crossbar_removes_center` | `PathBooleanV031Tests.RemoveInteriorPointsKeepsRingOutlineThroughCrossbar` |
| `remove_interior_for_ring_with_offset_crossbar_removes_center` | `PathBooleanV031Tests.RemoveInteriorPointsHandlesOffsetCrossbarRayCase` |
| `ring_with_offset_crossbar_ray_casting_issue` | `PathBooleanV031Tests.OffsetCrossbarGraphRetainsAllSixPinnedRayHits` |
| `remove_interior_for_ring_with_cross_removes_center` | `PathBooleanV031Tests.RemoveInteriorPointsKeepsTheOuterRingAcrossCrossingCrossbars` |
| `remove_overlapped_for_ring_does_not_remove_center` | `PathBooleanV031Tests.OverlappedPointCleanupPreservesEvenOddNestedLoops` |
| `remove_overlapped_for_ring_with_overlapping_crossbar`; `remove_overlapped_for_ring_with_crossbar_in_space` | `PathBooleanV031Tests.RemoveOverlappedPointsPreservesCrossbarAndFloatingCrossbarLoops` |
| `remove_interior_points_basic` | `PathBooleanV031Tests.RemoveInteriorPointsBasicMatchesPinnedOracle` |
| `self_collide_is_stable` | `GraphPathV031Tests.RepeatedSelfCollisionDoesNotAddMorePointsOrEdges` |
| `rectangle_add_graph_path` | `GraphPathV031Tests.CollidingPinnedOverlappingRectanglesProducesTwelveGraphEdges` |
| `rectangle_add` | `PathBooleanV031Tests.OverlappingRectanglesProducePinnedUnionIntersectionAndDifferenceContours` |
| `rectangle_add_with_shared_point`; `_2` through `_6` | `PathBooleanV031Tests.SharedPointUnionsMatchAllSixPinnedWindingAndSegmentationVariants` |

The exact `rectangle_add_graph_path` assertions compare 4 input edges and 12 post-collision edges; the named C# regression checks the same counts. `self_collide_is_stable` and its C# counterpart use the same seven-point polygon and accuracy `0.1`, then verify point and edge counts are unchanged by the second call. The six shared-point Rust functions are exercised as six cases by the C# matrix. This table maps test-level intent; it does not claim line-for-line assertion equivalence for every output, which remains governed by the pinned oracle fixtures and focused behavioral audits.
## Source-test crosswalk: `tests/bezier/path/arithmetic_chain_add.rs`

The exact 0.3.1 module has 14 active tests and is declared by `tests/bezier/path/mod.rs`. The two material ordered-output coverage gaps are the two-overlapping-circle case and `rectangle_add`, where current C# coverage does not call `PathAddChain` on the same exact inputs. The other chain-add cases have direct operation or fixture mappings below.

| Active Rust test | C# evidence |
| --- | --- |
| `add_two_overlapping_circles` | `PathBooleanV031Tests.OverlappingCircleUnionKeepsOnlyTheSourceCircleArcs` uses the same circles and pins union geometry through `PathAdd`; it does not call `PathAddChain` on this exact input. Tracked as a bounded operation-specific coverage gap in FLO-003. |
| `add_circle_inside_circle` | `PathBooleanV031Tests.PathAddChainMatchesPinnedOracleForNestedWideAndDisjointCircles` calls `PathAddChain` on the same concentric circles and checks pinned output. |
| `add_two_overlapping_circles_further_apart` | The same method calls `PathAddChain` on the same circle centers/radii and checks the pinned wide-overlap output. |
| `add_two_overlapping_circles_with_one_reversed` | `PathBooleanV031Tests.PathAddChainWithOneReversedCircleMatchesPinnedOracle` calls the operation with the same reversed input and compares the pinned output. |
| `add_two_non_overlapping_circles` | `PathAddChainMatchesPinnedOracleForNestedWideAndDisjointCircles` calls the operation on the same separated circles and compares the pinned output. |
| `add_two_doughnuts` | `PathBooleanV031Tests.PathAddChainMatchesPinnedOracleForTwoDoughnuts` uses the same inputs and compares the pinned platform fixture. |
| `remove_interior_points_basic` | `PathBooleanV031Tests.RemoveInteriorPointsBasicMatchesPinnedOracle` uses the same concave polygon and compares the pinned output. |
| `rectangle_add_graph_path` | `GraphPathV031Tests.CollidingPinnedOverlappingRectanglesProducesTwelveGraphEdges` uses the same rectangles and checks the graph fixture, including the 4-edge input and 12-edge collided graph. |
| `rectangle_add` | `PathBooleanV031Tests.OverlappingRectangleUnionIsStableAcrossBothInputWindings` uses the same rectangle coordinates through `PathAdd` and checks loop/segment counts, but the source calls `PathAddChain` and checks the ordered boundary endpoints. No exact-input ordered-output assertion for `PathAddChain` was found; tracked with the circle case in FLO-003. |
| `rectangle_add_with_shared_point` | Case A in `PathBooleanV031Tests.SharedPointUnionsMatchAllSixPinnedWindingAndSegmentationVariants`; calls `PathAddChain` and checks ordered boundary points. |
| `rectangle_add_with_shared_point_2` | Case B in the same method; direct chain call and ordered-point checks. |
| `rectangle_add_with_shared_point_3` | Case C in the same method; direct chain call and ordered-point checks. |
| `rectangle_add_with_shared_point_4` | Case D: `firstC` with `secondC.Reversed()`; the same method checks both `PathAdd` and `PathAddChain` against the pinned ordered boundary points. |
| `rectangle_add_with_shared_point_5` | Reversed-first/C case in the same method; direct chain call and reversed ordered-point checks. |
| `rectangle_add_with_shared_point_6` | Reversed-first/simple-rectangle case in the same method; direct chain call and ordered-point checks. |

The shared-point C# matrix also checks both `PathAdd` and `PathAddChain` and includes the additional winding/segmentation variant from `arithmetic_add.rs`. Circle and doughnut oracle fixtures are described in the [fixture generator README](../tests/FloCurves.Tests/Fixtures/Generators/README.md). This crosswalk confirms two missing exact-operation output assertions, not a runtime mismatch.
## Source-test crosswalk: tests/bezier/path/arithmetic_complicated_paths.rs

The exact 0.3.1 file has six active tests and is declared by tests/bezier/path/mod.rs. Their intent maps as follows:

| Active Rust test | C# evidence |
| --- | --- |
| remove_interior_points_1 | PathComplicatedArithmeticV031Tests.FullFlowBetweenMatchesBothPinnedBaselinesAndPreservesVersionDifference; this preserves the full difficult FlowBetween geometry case. |
| remove_interior_points_1_without_failing_section | PathComplicatedArithmeticV031Tests.FlowBetweenWithoutFailingSectionMatchesPinnedV031RustOutput. |
| remove_interior_points_complex_2 | PathComplicatedArithmeticV031Tests.ComplexTwoCleanupMatchesPinnedV031AndPreservesVersionDifference. |
| remove_interior_points_complex_2_without_healing | PathComplicatedArithmeticV031Tests.ComplexTwoWithoutHealingMatchesPinnedV031ExteriorGeometry and ComplexTwoWithoutHealingMatchesPinnedV031FullGraphTopology. |
| remove_interior_points_3 | PathComplicatedArithmeticV031Tests.RemoveInteriorPointsThreeMatchesPinnedV031CleanupGeometry and RemoveInteriorPointsThreeMatchesPinnedV031ExteriorPaths. |
| remove_interior_points_4 | PathComplicatedArithmeticV031Tests.RemoveInteriorPointsFourMatchesPinnedV031AndKeepsVersionSpecificCurveCount. |

These source fixtures target difficult curve cleanup and path-following behavior. Their C# counterparts compare the pinned output geometry, exterior path structure, and—where the Rust test exposes GraphPath state—ordered points and edge topology. No distinct uncovered behavior was established by this file-level crosswalk. The remaining arithmetic module inventory and broader GraphPath distributions remain open under FLO-003 and FLO-012.

## Source-test crosswalk: tests/bezier/path/arithmetic_sub.rs

The exact 0.3.1 module tree declares this file's four active tests:

| Active Rust test | C# evidence |
| --- | --- |
| subtract_circles | PathBooleanV031Tests.OverlappingCircleSubtractionKeepsPinnedSourceArcCounts. |
| create_doughnut; erase_all | PathBooleanV031Tests.SubtractionCreatesDoughnutsAndCanEraseTheEntireSubject. |
| cut_corners | PathBooleanV031Tests.RectangleSubtractionCutsAnExactTopRightCornerContour. |

The C# cases compare resulting loop counts and pinned contour geometry for the overlapping-circle, hole/erase, and rectangle-corner scenarios. No distinct uncovered behavior was established by this source-file crosswalk.
## Audit result

This records an API and source review; it adds no implementation or new test code. The independent curved GraphPath collision matrix is tracked separately. Recheck this inventory whenever the pinned baseline or C# mapping changes.
