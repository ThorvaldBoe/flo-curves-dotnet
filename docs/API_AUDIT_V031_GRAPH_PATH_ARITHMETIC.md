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

## Audit result

This records an API and source review; it adds no implementation or new test code. The independent curved GraphPath collision matrix is tracked separately. Recheck this inventory whenever the pinned baseline or C# mapping changes.
