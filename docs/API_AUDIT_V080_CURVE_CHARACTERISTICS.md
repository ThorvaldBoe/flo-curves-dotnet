# flo_curves 0.8.0 Curve Characteristics API Audit

## Baseline

This audit uses the published `flo_curves-0.8.0.crate` archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The inspected source is `src/bezier/{mod.rs,characteristics.rs}` at that commit. The module is private but re-exports `characteristics::*` through `bezier`, making its public items part of the crate API.

## Rust public surface

`CurveCategory` is a `Copy + Clone + PartialEq + Debug` enum with `Point`, `Linear`, `Arch`, `SingleInflectionPoint`, `DoubleInflectionPoint`, `Parabolic`, `Cusp`, and `Loop` variants. `CurveFeatures` has the same feature categories, with payloads for the inflection and loop variants: `SingleInflectionPoint(f64)`, `DoubleInflectionPoint(f64, f64)`, and `Loop(f64, f64)`; it has the same derives.

The module exports four functions:

- `characterize_cubic_bezier(&w1, &w2, &w3, &w4) -> CurveCategory`.
- `features_for_cubic_bezier(&w1, &w2, &w3, &w4, accuracy) -> CurveFeatures`.
- `characterize_curve<C: BezierCurve>(&C) -> CurveCategory`.
- `features_for_curve<C: BezierCurve>(&C, accuracy) -> CurveFeatures`.

The generic functions accept any source `BezierCurve` implementation, subject to its coordinate bounds.

## C# mapping and behavior review

The versioned API is exposed through `FloCurves.V0_8_0.Bezier.BezierAlgorithms`, `CurveCategory`, `CurveFeatureKind`, and `CurveFeatures`. `CharacterizeCubicBezier` and `FeaturesForCubicBezier` map the direct four-point functions. `CharacterizeCurve` and `FeaturesForCurve` each expose built-in `Curve<TPoint>` and generic `IBezierCurve<TCurve,TPoint>` forms.

Rust's payload-bearing `CurveFeatures` enum is represented as `CurveFeatureKind` plus a `CurveFeatures` readonly record struct containing `Kind`, `FirstT`, and `SecondT`. Equality compares only the payloads relevant to each variant, matching the source enum's value-equality intent; the C# representation also exposes the payload properties for variants that do not carry them in Rust. The C# representation therefore preserves the algorithmic result but adapts the type shape. `CurveCategory` mirrors the eight named variants. The audit found all four public functions and both public result types represented; no missing named API was confirmed.

## Existing behavioral QA

Rust's pinned unit cases cover loops and self-intersection parameters, single and double inflections, cusps, arches, parabolic cases, reversed curves, and degenerate controls. The C# suite covers those categories and degenerate/reversal cases in `CurveCharacteristicsV080Tests`; `BezierV080Tests.DirectCubicCharacterizationMatchesCurveOverloads` exercises both direct cubic entry points. `CurveCharacteristicsRustOracleTests` compares category, feature kind, and feature parameters for 4,096 deterministic curves per baseline from the pinned Rust sources, with documented parameter tolerances for clipping drift. Keep the Rust tests and generated oracle corpus as behavioral QA when changing this module.

## Active source-test mapping

The published 0.8.0 `characteristics.rs` test module has 26 active `#[test]` cases. Its direct assertion groups map to the C# suite as follows:

| Rust 0.8.0 source assertions | C# coverage |
| --- | --- |
| `canonical_curve_coeffs_are_valid_1` | The canonical transform is private. The C# suite does not assert intermediate canonical coordinates; observable classifier/features are compared by `CurveCharacteristicsRustOracleTests`. |
| `detect_loop_1`, `detect_loop_2`, `detect_loop_3`; `detect_loop_1_feature` | `DetectsPinnedLoopAndReturnsMatchingIntersectionParameters`, `FindsPinnedLoopFeatureForTheFirstSourceFixture`, and `ClassifiesRemainingPinnedLoopNonLoopAndDegenerateFixtures` cover all three loop cases and verify the feature parameters meet on the curve. |
| `not_loop_1` through `not_loop_5`; `arch_1`, `arch_2` | `ClassifiesPinnedLoopCuspArchAndParabolicCases`, `PreservesPinnedNonLoopAndReversalClassifications`, and `ClassifiesRemainingPinnedLoopNonLoopAndDegenerateFixtures` pin the expected categories, including reversed controls. |
| `cusp_1`; `single_inflection_1`, `single_inflection_1_feature` | `ClassifiesPinnedLoopCuspArchAndParabolicCases` pins the cusp; `FindsPinnedSingleInflectionFeature` pins and geometrically validates the single-inflection parameter. |
| `double_inflection_1`, `double_inflection_1_feature` | `FindsPinnedDoubleInflectionFeatures` pins and validates both feature parameters. |
| `degenerate_single_point`, `degenerate_horizontal_line`, `degenerate_horizontal_line_overlapping_control_points`, `degenerate_line_only_two_control_points`, `degenerate_line_overlapping_all_control_points`, `features_for_degenerate_line_overlapping_all_control_points`, `degenerate_cubic_curve`, `degenerate_cubic_curve_feature`, `degenerate_needs_reversal` | `ClassifiesPinnedPointLinearAndDegenerateCurves`, `PreservesPinnedNonLoopAndReversalClassifications`, and `ClassifiesRemainingPinnedLoopNonLoopAndDegenerateFixtures` cover the point/line/cubic categories, the all-control-points-overlapping linear feature result, and reversal-sensitive classification. |

The direct cubic entry points are also compared to curve overloads in `BezierV080Tests.DirectCubicCharacterizationMatchesCurveOverloads`. The 4,096-row-per-baseline deterministic oracle differentially checks categories, feature kinds, and parameters. The internal canonical-coordinate assertion is indirectly covered through public results, but the intermediate coordinates are not independently pinned in C#.
## Audit result

This source/API review found no missing public symbol or uncovered active behavioral assertion in the bounded module audit. The canonical-transform intermediate coordinates remain an internal Rust-only assertion, with observable behavior covered by the differential corpus. Recheck against the pinned archive if the baseline or C# API changes.
