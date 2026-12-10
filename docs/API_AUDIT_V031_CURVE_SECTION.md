# flo_curves 0.3.1 CurveSection API and source-test audit

## Baseline

This audit uses the exact flo_curves `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. The active tests are `tests/bezier/section.rs` at the same commit. The crate manifest pins `roots` 0.0.6; CurveSection itself does not call the roots dependency.

## Rust public surface

`bezier::section` is private and `bezier/mod.rs` re-exports its public `CurveSection<'a, C>` type. The type requires `C: BezierCurve + 'a`, derives `Clone`, and stores a borrow of the source curve plus an affine mapping from section `t` to source `t`. Its fields are private. `CurveSection` implements `Geo<Point=C::Point>` and `BezierCurve`.

The public constructor and inherent methods are:

| Rust item | Contract | C# counterpart |
| --- | --- | --- |
| `CurveSection::new(&'a C, t_min, t_max)` | Stores the source curve and the unvalidated parameter interval. | `CurveSection<TCurve,TPoint>(TCurve, tMin, tMax)` and built-in convenience `CurveSection<TPoint>(Curve<TPoint>, tMin, tMax)`. |
| `t_for_t(t)` | Maps section parameter to original-curve parameter as `t * (t_max-t_min) + t_min`. | `TForT(double)`. |
| `is_tiny()` | Returns `abs(t_max-t_min) < SMALL_DISTANCE`, where the tag defines `SMALL_DISTANCE = 0.001`. | `IsTiny`. |
| `subsection(t_min,t_max)` | Creates another section over the same original curve, composing the parent parameter mapping. | `Subsection(double,double)` and the equivalent `Section` convenience. |
| `original_curve_t_values()` | Returns the original interval `(t_min, t_max)`. | `OriginalCurveTValues()`. |
| `section_t_for_original_t(t)` | Inverts the affine mapping; no zero-width guard is added. | `SectionTForOriginalT(double)`. |

The `BezierCurve` implementation returns the source curve evaluated at mapped endpoints and delegates `point_at_pos(t)` to the source at `t_for_t(t)`. `control_points()` computes the subsection by two de Casteljau subdivisions and memoizes the controls in `RefCell<Option<_>>`; the cache is cloned with the derived `Clone`. The trait default `BezierCurve::section(&self, t_min, t_max)` constructs `CurveSection` from the borrowed self. Rust retains the exact source object by reference and its type-level lifetime; C# stores a generic value/reference because it has no safe long-lived ordinary borrow. For class-based C# curves, the source object reference is retained; a mutable struct curve is copied.

The C# implementation has a `ToCurve` conversion helper, but it is internal in the versioned surface. `Reverse` and `Subdivide` have generic output-factory overloads that preserve the Rust factory contract as well as built-in-returning conveniences. C#'s `CurveSectionExtensions.Section` is a built-in-curve convenience in addition to the generic interface default.

## Active source-test mapping

| Pinned Rust assertion | C# coverage | Result |
| --- | --- | --- |
| `section_points_match`: 11 section samples at `t * 0.5 + 0.25` match the original curve within `1e-4`. | `CurveSectionV031Tests.SectionParametersAndPointsMapToTheOriginalCurve`. | Direct value and tolerance mapping. |
| `generate_curve_from_section`: `Curve::from_curve(section)` yields 11 samples matching `t * 0.4 + 0.2` within `1e-4`. | `CurveSectionV031Tests.SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` now calls the public `Curve<Coord2>.FromCurve(section)` factory and checks all 11 samples. | The former test used the internal `ToCurve` helper; this change covers the source factory call shape. |
| `section_of_section`: subsection samples match the original at `t * 0.25 + 0.375` within `1e-4`. | `CurveSectionV031Tests.GenericSectionRetainsCustomCurveImplementation` now gets the section through the `IBezierCurve<CustomCurve,Coord2>.Section` default, creates the subsection, and checks all 11 samples. | Closes the missing nested-section value assertion and generic interface call shape. |
| `recover_original_t_values`: directly checks `original_curve_t_values() == (0.2,0.6)`. | `CurveSectionV031Tests.SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` uses `(0.2,0.6)` for mapped-parameter and converted-curve sample assertions but does not call `OriginalCurveTValues()` for this interval. | Direct interval-tuple assertion is missing; tracked under [FLO-013](PARITY_ISSUES/FLO-013-versioned-curve-section-assertions.md). |
| `map_t_values_back_to_section`: original parameters `0.2`, `0.4`, `0.6` map to `0`, `0.5`, `1` within `0.01`. | The same test checks all three values. | Covered. |
| `recover_original_t_values_from_subsection`: nested interval `(0.375,0.625)`. | `CurveSectionV031Tests.SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` and `GenericSectionRetainsCustomCurveImplementation`. | Covered. |

`CurveSectionFactoryTests` separately exercises caller-selected `Reverse<TResultCurve>` and `Subdivide<TResultCurve>` outputs. Curve-curve clipping tests exercise section controls and parameter intervals as part of their own operation, but are not used as substitutes for the direct section assertions above.

No production behavior mismatch was found. The added tests fill the two direct call-shape/source-assertion gaps; all source numeric tolerances are retained.
