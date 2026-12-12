# flo_curves 0.8.0 Bézier overlap API audit

## Baseline and exported API

The implementation baseline is the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive manifest depends on `roots` 0.0.8. `src/bezier/mod.rs` declares `overlaps` private and re-exports its public items with `pub use overlaps::*`. The archive omits `tests/`; active tests below were read from the embedded source commit.

The module exports one operation:

```rust
pub fn overlapping_region<C1: BezierCurve, C2: BezierCurve>(
    curve1: &C1,
    curve2: &C2,
) -> Option<((f64, f64), (f64, f64))>
where
    C1::Point: Coordinate + Coordinate2D,
    C2: BezierCurve<Point = C1::Point>,
```

The C# mapping is `FloCurves.V0_8_0.Bezier.BezierAlgorithms.OverlappingRegion<TPoint>(Curve<TPoint>, Curve<TPoint>)` and the generic `OverlappingRegion<TCurve1, TCurve2, TPoint>` overload. The generic overload constrains both curve types to `IBezierCurve<TSelf,TPoint>` and the shared point to `struct, IVectorCoordinate2D<TPoint>`. These bounds express Rust's common associated point type and 2D coordinate contract. `BezierCurve`'s `Clone + Sized` bounds are represented through the C# self-type interface and `Clone()` member. The concrete overload is an additional C# convenience.

The result is nullable and, when present, contains parameter pairs for the first and second input curve. Pair ordering follows the coincident section correspondence; it is not normalized, so a pair may descend when that curve is traversed in the opposite direction. This detects a shared region. The separate `curve_intersects_curve_clip` operation reports discrete intersection parameter pairs and is not an equivalent API even where its output marks the boundaries of a coincident region.

## Release behavior compared with 0.3.1

The 0.8.0 implementation retains 0.3.1's endpoint-parameter lookup, collinear shortcut, and section-control comparison. It adds handling for endpoint-wrapped overlap: when neither start endpoint is on the other curve but both end endpoints lie on the other curve, it constructs the paired ranges across the shared section. It also rejects tiny endpoint ranges whose evaluated endpoints are within `SMALL_DISTANCE`. These version-specific branches correspond to the endpoint/wraparound and near-zero distinctions recorded in `API_DIFFERENCES.md`.

The following case exercises the endpoint-wrapped branch. The first line curve spans x=0..4; the second runs backward from x=5..2. Both starts are outside the other segment, while each end lies in the other's interior. The published archive returned:

```text
forward = Some(((0.5, 1.0), (1.0, 0.3333333333333333)))
reverse = Some(((0.3333333333333333, 1.0), (1.0, 0.5)))
```

This result was generated with `cargo run --offline` against the published archive using Rust 1.100.1; only a disposable extracted copy and a small consumer project were used. The regression `CurveOverlapV080Tests.DetectsPartialCollinearOverlapWhenBothStartsAreOutsideTheOtherCurve` checks both ordered pairs. No upstream files or archive contents were modified.

## Active source-test mapping

The embedded source commit's `tests/bezier/overlaps_tests.rs` has 22 active tests. The 0.3.1 mapping in [API_AUDIT_V031_OVERLAPS.md](API_AUDIT_V031_OVERLAPS.md) applies to the first ten tests: the seven simple curve/line cases and `overlaps_with_known_curve_1` through `_3` map to `CurveOverlapV080Tests.DetectsAnExactCurveAndItsSubsection`, `GenericOverlapAcceptsASectionAsADistinctCurveTypeInEitherOrder`, `MatchesPinnedSubsetAndSameCurveParameterRanges`, `DetectsCoincidentReversedCurves`, and `MatchesPinnedKnownCurveOverlapNegativeAndPositiveCases`.

| Additional active Rust assertion | C# coverage |
| --- | --- |
| `collinear_lines_1`, `collinear_lines_2` | `MatchesPinnedCollinearLineOverlapDirectionsAndReparameterizations` checks the diagonal pair in both argument orders. |
| `collinear_lines_3a`, `collinear_lines_3b`, `collinear_lines_3c` | The same C# test checks the vertical down/back/up variants in the same orders. |
| `collinear_lines_both_overlap_partial_same_direction`, `collinear_lines_both_overlap_partial_opposite_directions` | The same test checks the first two `lineFixtures` for same- and opposite-direction partial overlap. |
| `collinear_lines_first_entirely_overlaps_second`, `collinear_lines_second_entirely_overlaps_first`, and both `_reversed` variants | The same test checks the four contained/containing direction variants in `lineFixtures`. |
| `collinear_lines_same_lines` | The same test checks the close endpoint/control parameterization in its final line fixture. |

The direct 0.8.0 tests also cover custom `TForPoint` dispatch (`GenericOverlapDispatchesCustomTForPoint`), distinct generic curve types and both orders for section curves, degenerate endpoint chords, and near-tiny endpoint rejection. `CurveCurveClipTests.GenericOverlapValidationUsesCustomSectionsInBothBaselines` separately checks generic `Section` dispatch. These cases go beyond the active overlap source tests.

## Result

The existing C# tests asserted success but did not retain the precise parameter ranges for the three active simple line cases; `MatchesPinnedCollinearLineOverlapDirectionsAndReparameterizations` now checks those returned ranges as well. Source-mapped overlap parameter assertions now match Rust's strict `<0.001` limits. The endpoint-wrapped branch also had no direct regression despite the existing partial/reversed collinear matrix, so one focused two-order case was added with expected tuples from the published archive. Together these changes cover the outputs of all 22 active overlap source tests. The separate `intersection.rs::collide_close_to_circle_1/2` per-segment caps and zero-hit cases now also have direct C# coverage in `CurveLineIntersectionFixturesV080Tests.CloseToCircleIntersectionCountsStayWithinPinnedPerSegmentBounds`. No production change was needed.
