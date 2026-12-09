# flo_curves 0.3.1 Bézier overlap API audit

## Baseline and export

This audit uses the exact upstream tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; its manifest depends on `roots = "0.0.6"`. In `src/bezier/mod.rs`, `overlaps` is a private module and `pub use self::overlaps::*` re-exports its public function from `flo_curves::bezier`.

The sole public item in `src/bezier/overlaps.rs` is:

```rust
pub fn overlapping_region<C1: BezierCurve, C2: BezierCurve>(
    curve1: &C1,
    curve2: &C2,
) -> Option<((f64, f64), (f64, f64))>
where
    C1::Point: Coordinate + Coordinate2D,
    C2: BezierCurve<Point = C1::Point>,
```

The C# mapping is `V0_3_1.Bezier.BezierAlgorithms.OverlappingRegion<TPoint>(Curve<TPoint>, Curve<TPoint>)` and its generic `OverlappingRegion<TCurve1, TCurve2, TPoint>` overload. The latter requires both self-typed `IBezierCurve` constraints and `TPoint : struct, IVectorCoordinate2D<TPoint>`. These map Rust's shared associated point type and 2D coordinate bounds; the concrete overload is a convenience. Rust's `Clone + Sized` requirements arrive through `BezierCurve`; C# represents its self type in `IBezierCurve<TSelf,TPoint>` and exposes `Clone()`.

The nullable C# result contains two ordered parameter pairs, named `First` and `Second`. They correspond to `curve1` and `curve2`. Their endpoints follow the overlap correspondence; they are not normalized low-to-high intervals. In particular, reversing traversal can produce a descending pair. The operation reports a coincident region, not isolated intersections: the separate `curve_intersects_curve_clip` API returns discrete parameter pairs for curve intersections and has its own accuracy argument and endpoint behavior.

## Behavior and active source-test map

The pinned implementation first finds endpoint parameters using each curve's `t_for_point`. If either endpoint cannot be paired, or either parameter span is smaller than `SMALL_T_DISTANCE`, it returns `None`. Collinear curves whose endpoints and controls lie within `SMALL_DISTANCE` of the line through `curve1`'s endpoints return the paired ranges directly. Otherwise it sections both curves over those ranges (swapping the section controls when a range descends) and accepts the region when corresponding controls are within `SMALL_DISTANCE`.

| Active Rust test at the pinned commit | C# coverage |
| --- | --- |
| `tests/bezier/overlaps.rs::simple_overlapping_curves` | `CurveOverlapV031Tests.DetectsAnExactCurveAndItsSubsection` checks the first curve's subsection parameters. |
| `simple_overlapping_curves_curve2_larger` | `MatchesPinnedSameCurveAndReversedSubsetRanges` checks both returned parameter pairs and their correspondence. |
| `simple_overlapping_curves_same` | `MatchesPinnedSameCurveAndReversedSubsetRanges` checks the identical full range. |
| `simple_overlapping_curves_reversed` | `DetectsCoincidentReversedCurves` checks descending first-curve parameters and ascending second-curve parameters. |
| `simple_overlapping_lines` | `MatchesPinnedLineSubsetAndKnownCurveOverlapCases` checks the line subsection range. |
| `overlapping_lines_same` | `MatchesPinnedLineSubsetAndKnownCurveOverlapCases` checks an identical line curve. |
| `overlapping_lines_with_different_t_values` | `MatchesPinnedLineSubsetAndKnownCurveOverlapCases` checks collinear curves whose parameterizations differ. |
| `overlaps_with_known_curve_1` | `MatchesPinnedLineSubsetAndKnownCurveOverlapCases` pins `None` for the first known pair; the C# test also checks both endpoint-solvability preconditions. |
| `overlaps_with_known_curve_2` | The same C# test pins `None` for the second known pair and checks the source's asymmetric endpoint-solvability precondition. |
| `overlaps_with_known_curve_3` | The same C# test checks a positive result in both argument orders. |

Additional C# coverage in `CurveOverlapV031Tests` rejects curves sharing only one endpoint. `CurveCurveClipTests.GenericOverlapValidationUsesCustomSectionsInBothBaselines` checks custom `Section` dispatch; the generic overlap overload's per-curve `TForPoint` dispatch is also documented and tested in the overlap implementation follow-up recorded in `PORTING_PLAN.md`. These extend the active Rust overlap assertions without changing the pinned contract.

The Rust overlap tests test coincident-region detection only. `tests/bezier/intersection.rs` and the C# `CurveCurveClip*` suites separately exercise point intersections and clipping. Their identical/partial coincidence fixtures may touch the same geometry, but they assert intersection-boundary outputs rather than the `Option` region and its paired parameter ranges; they are not substitutes for the direct overlap tests above.

## Result

The current 0.3.1 C# tests map all ten active overlap tests from the exact tag and cover both concrete curves and the generic custom-curve dispatch contract. No missing public symbol or confirmed behavior mismatch was found, so this audit adds no duplicate fixture.
