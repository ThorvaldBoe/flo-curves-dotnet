# flo_curves 0.3.1 Curve Characteristics API Audit

## Baseline

This audit uses the upstream `0.3.1` tag at commit `fccd933942532562557be2a61a706ebc0a1f1888`. The inspected source is `src/bezier/{mod.rs,characteristics.rs}` at that commit. `characteristics` is a private module re-exported through `bezier`, so its public items are part of the crate API.

## Rust public surface

`CurveCategory` is a `Copy + Clone + PartialEq + Debug` enum with `Point`, `Linear`, `Arch`, `SingleInflectionPoint`, `DoubleInflectionPoint`, `Parabolic`, `Cusp`, and `Loop` variants. `CurveFeatures` has the same feature categories, with payloads for inflections and loops: `SingleInflectionPoint(f64)`, `DoubleInflectionPoint(f64, f64)`, and `Loop(f64, f64)`; it has the same derives.

The module exports four functions:

- `characterize_cubic_bezier(&w1, &w2, &w3, &w4) -> CurveCategory`.
- `features_for_cubic_bezier(&w1, &w2, &w3, &w4, accuracy) -> CurveFeatures`.
- `characterize_curve<C: BezierCurve>(&C) -> CurveCategory`.
- `features_for_curve<C: BezierCurve>(&C, accuracy) -> CurveFeatures`.

The generic functions accept any source `BezierCurve` implementation subject to its coordinate bounds.

## C# mapping and behavior review

The versioned API is exposed through `FloCurves.V0_3_1.Bezier.BezierAlgorithms`, `CurveCategory`, `CurveFeatureKind`, and `CurveFeatures`. `CharacterizeCubicBezier` and `FeaturesForCubicBezier` map the direct four-point functions. `CharacterizeCurve` and `FeaturesForCurve` each expose built-in `Curve<TPoint>` and generic `IBezierCurve<TCurve,TPoint>` forms.

As in 0.8.0, Rust's payload-bearing `CurveFeatures` enum is represented as `CurveFeatureKind` plus a `CurveFeatures` readonly record struct with `Kind`, `FirstT`, and `SecondT`. Equality checks only the payloads associated with the active feature kind. C# also exposes both payload properties for variants without payloads in Rust, so the type shape is adapted while the algorithmic result is preserved. `CurveCategory` mirrors the eight named variants. This audit found all four public functions and both public result types represented; no missing named API was confirmed.

The 0.3.1 classifier and feature algorithms remain versioned independently from the 0.8.0 code. Preserve the pinned 0.3.1 reversed-collinearity behavior and source-specific loop parameter results rather than replacing it with the later implementation.

## Existing behavioral QA

The upstream unit cases cover loop classification and self-intersection parameters, both inflection kinds, cusps, arches, reversed and degenerate controls, and direct self-intersection queries. C# coverage is in `CurveCharacteristicsV031Tests`; `BezierV031Tests` exercises both direct cubic entry points against the corresponding curve overloads. `CurveCharacteristicsRustOracleTests` compares category, feature kind, and parameters for a deterministic 4,096-curve corpus per baseline generated against both pinned versions. Keep the exact 0.3.1 fixtures as behavioral QA when changing this module.

## Active source-test mapping

The exact-tag inline test module contains 24 active tests. The direct source assertion map is:

| Rust 0.3.1 assertion | C# coverage |
| --- | --- |
| `canonical_curve_coeffs_are_valid_1` | The canonical transform is private and has no C# public-contract counterpart. Its observable categories/features are differentially covered by `CurveCharacteristicsRustOracleTests`; there is no direct C# assertion over the internal canonical control coordinates. |
| Integration `detect_loop_1` (`(110,150)` through `(287,227)` and `(70,205)` to `(205,159)`); inline `detect_loop_1`, `detect_loop_2`, `detect_loop_3`; `not_loop_1` through `not_loop_5` | `ClassifiesTheExactIntegrationLoopFixture` uses the exact integration input and checks `Loop`. The distinct inline unit-test loop inputs map to `MatchesRemainingPinnedNotLoopAndArchInputs`, `MatchesPinnedCategoryAndFeatureCasesAcrossThe031Surface`, `DetectsPinnedLoopAndFindsItsFeatureParameters`, and `MatchesPinnedReversedNonLoopAndDegenerateInflectionClassification`. |
| `detect_loop_1_feature` | `DetectsPinnedLoopAndFindsItsFeatureParameters`, `FindsPinnedSimpleSelfIntersection`, and `FindsPinnedNarrowLoopSelfIntersection` check the returned parameters by evaluating the two points. |
| `cusp_1` | `MatchesPinnedCategoryAndFeatureCasesAcrossThe031Surface` pins the cusp category. |
| `single_inflection_1`, `single_inflection_1_feature` | `MatchesPinnedCategoryAndFeatureCasesAcrossThe031Surface` pins the category/kind; `PreservesPinnedReversedDegenerateInflectionClassification` and `ReversedCollinearityMapsInteriorDoubleInflectionParameterLike031` pin source-specific parameter results. |
| `arch_1`, `arch_2` | `MatchesRemainingPinnedNotLoopAndArchInputs` explicitly pins `arch_1`; `MatchesPinnedCategoryAndFeatureCasesAcrossThe031Surface` pins the other arch result. |
| `double_inflection_1`, `double_inflection_1_feature` | `MatchesPinnedCategoryAndFeatureCasesAcrossThe031Surface` and `MatchesPinnedReversedNonLoopAndDegenerateInflectionClassification` pin the category and validate the returned inflection parameters geometrically. |
| `degenerate_single_point`, `degenerate_horizontal_line`, `degenerate_horizontal_line_overlapping_control_points`, `degenerate_line_only_two_control_points`, `degenerate_cubic_curve`, `degenerate_cubic_curve_feature`, `degenerate_needs_reversal` | `MatchesPinnedCategoryAndFeatureCasesAcrossThe031Surface`, `MatchesPinnedReversedNonLoopAndDegenerateInflectionClassification`, and `PreservesPinnedReversedDegenerateInflectionClassification` cover point/line/cubic degeneracies, feature parameters, and reversal-sensitive classification. |

`BezierV031Tests` also calls both public four-point entry points and compares them with their curve overloads. The 4,096-row-per-baseline deterministic C# Rust oracle additionally compares category, feature kind, and returned parameters. The private canonical-coordinate unit assertion is therefore covered indirectly through public outputs and the larger differential corpus, but its intermediate coordinates are not asserted directly.
## Audit result

This is a source/API review with no implementation changes. No missing public symbol or confirmed behavior gap was found in this bounded module audit. Recheck against the pinned tag if the baseline or C# API changes.

## Integration loop-feature source-test crosswalk

The exact-tag tests/bezier/characteristics.rs::detect_loop_2_features uses the narrow-loop cubic start (549.2899780273438,889.4202270507813), controls (553.4288330078125,893.8638305664063)/(542.5203247070313,889.04931640625), and end (548.051025390625,891.1853637695313). CurveCharacteristicsV031Tests.FindsPinnedIntegrationLoopFeature uses the same points and feature tolerance 0.01, requires a Loop feature, then checks the two evaluated feature points are within 0.01. This covers the source case's feature-kind and point-proximity assertions.
