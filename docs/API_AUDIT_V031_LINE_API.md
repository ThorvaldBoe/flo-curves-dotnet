# flo_curves 0.3.1 Line API Audit

## Baseline and exports

This audit uses the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. `src/line/mod.rs` re-exports `Line`, `Line2D`, the coefficient functions, line/line intersection and clipping, and line-to-Bézier conversion. It also re-exports `Geo` from the shared geometry module.

## Rust public surface

`Line: Geo` requires `from_points(p1, p2) -> Self` and `points() -> (Point, Point)`. Its defaults are `point_at_pos(t)` and `pos_for_point(&point)`. The default parameter lookup scans every coordinate component and uses the first non-negligible line delta (`abs(delta) > 1e-6`); if no component qualifies it returns zero.

`Line2D` associates a point with `Coordinate + Coordinate2D` and exposes normalized `coefficients()`, signed `distance_to(point)`, and `which_side(point) -> i8`. A blanket implementation applies to any cloneable 2D `Line`. The public free functions are:

- `line_coefficients_2d_unnormalized(line)` and `line_coefficients_2d(line)`, accepting `Line + ?Sized` with 2D point bounds.
- `line_intersects_line(line1, line2) -> Option<Point>`, which accepts two values of the same `Line` type and only returns intersections within both finite segments.
- `line_clip_to_bounds(line, bounds) -> Option<Line>`, returning the same line type clipped to a 2D rectangle.
- `line_to_bezier(line) -> CurveFactory`, returning a caller-selected `BezierCurveFactory` with the same point type.

The basic source line is a tuple of two points; the module defines no named `Line` struct. The unnormalized coefficient function returns `(0,0,0)` for coincident endpoints. The normalized function then divides by a zero magnitude and returns NaNs, despite the source comment also promising zero coefficients.

## C# mapping and adaptations

The versioned C# surface is under `FloCurves.V0_3_1.Line`. `ILine<TSelf,TPoint>` inherits `IGeo<TPoint>` and maps the required constructor/accessor and default interpolation/parameter methods. `Line2DExtensions` maps the blanket `Line2D` operations for arbitrary self-typed line implementations and supplies tuple-line overloads. `LineOperations` maps the normalized and unnormalized coefficients, finite segment intersection, clipping, and caller-selected curve conversion.

The tuple-backed `TupleLine<TPoint>` and built-in `Line<TPoint>` are convenience wrappers around Rust's tuple representation. `Line<TPoint>` retains built-in 2D convenience methods, while generic APIs preserve custom line types. `TryLineIntersection` represents Rust `Option<Point>` with a boolean and `out` value; `TryClipToBounds` similarly represents `Option<Line>` and retains the selected C# line type. `sbyte` corresponds to Rust `i8`. The C# surface has extra overloads for tuples, separate endpoint pairs, and distinct line types; these are adapters and do not replace the generic same-type source forms.

No public line/ray intersection function exists in the pinned 0.3.1 module. Such operations belong only to the 0.8.0 baseline. The zero-length normalized-coefficient NaN behavior is recorded and tested separately in [the cross-version behavior inventory](API_DIFFERENCES.md#generic-line-coefficients).

## Existing coverage and audit result

`GenericLineApiParityTests`, `LineV031Tests`, and the 0.3.1 intersection/clipping cases cover built-in and custom lines, generic coefficients, component-wise parameter lookup, finite-segment intersection, clipping, and factory-selected curve conversion. The pinned API operations and generic contracts all have C# counterparts; no missing public line symbol was found. This bounded API audit does not replace the existing edge-case differential tests.

`LineIntersectionRustOracleV031Tests` additionally pins a disjoint parallel-segment miss and finite crossings whose determinant is the representable `f64` immediately below, exactly equal to, and immediately above `2e-12`. The tag's `line_intersects_line` divides directly by the determinant and applies only `[0,1]` checks to the resulting segment parameters; there is no near-parallel cutoff. All three shallow crossings return `(0.5, 0)`. The 0.3.1 line module has no ray-intersection functions, so the 0.8.0 ray-ray cutoff has no 0.3.1 counterpart.

## Finite intersection and rectangle-clipping source-test map

At the exact tag, `tests/line/intersection.rs` is declared by the test root and contains 11 active tests with no ignored tests. The source cases map by their input coordinates and expected values as follows:

| Rust test function(s) | C# counterpart |
| --- | --- |
| `intersection_at_0_0`, `intersection_at_other_point`, `no_intersection` | `LineV031Tests.FiniteLineIntersectionsMatchThePinnedPointsAndMiss` checks the origin crossing, `(30,40)` crossing, and disjoint segment. |
| `line_in_bounds`, `horizontal_clipped_line`, `horizontal_clipped_line_inside_to_outside`, `horizontal_clipped_line_inside_to_outside_reverse`, `vertical_clipped_line_inside_to_outside` | `LineV031Tests.RectangleClippingMatchesPinnedInsideAndEndpointOrderCases` checks the same in-bounds segment, horizontal full/partial clips in both endpoint orders, and vertical partial clip. |
| `line_out_of_bounds_right`, `line_out_of_bounds_left`, `line_out_of_bounds_crossing` | The same C# rectangle-clipping test checks all three no-intersection results. |

All active assertions in this file have C# coverage; the extra near-parallel `LineIntersectionRustOracleV031Tests` are supplemental differential cases, not replacements for these source inputs.

## Coefficient source-test map

At the exact tag, `tests/line/coefficients.rs` is declared by the line test module and contains **8 active tests and 0 ignored tests**.

| Rust test function(s) | C# counterpart |
| --- | --- |
| `points_on_line_are_on_line_1` through `_4` | `LineV031Tests.CoefficientsContainEveryPinnedLineSampleAndPreserveSignedDistance` samples the same forward/reversed diagonal, horizontal, and vertical segments at the same 17 parameter values. |
| `points_on_line_are_on_line_5` | The same C# sample test checks normalized coefficients for the same vertical line. |
| `distance_from_horizontal_line`, `distance_from_vertical_line`, `distance_from_diagonal_line` | `LineV031Tests.CoefficientsProjectPointsAndReportDistance` and `CoefficientsContainEveryPinnedLineSampleAndPreserveSignedDistance` check the same zero, positive, and negative signed-distance inputs and tolerances. |

The source module's direct coefficient and signed-distance assertions are all represented. Degenerate normalized coefficients and additional signed-distance cases are supplemental C# regressions.

`TupleLineV031Tests.TupleLineSupportsTwoDimensionalOperationsAndConversion` now exercises tuple `Coefficients` and `UnnormalizedCoefficients` adapters directly and calls both endpoint-based static `LineOperations` coefficient overloads. It compares their results with the versioned `Line<TPoint>` instance for identical endpoints. These supplemental C# call shapes are now directly covered; the Rust source module exposes no named endpoint-based static overload.

Recheck the inventory against the exact tag whenever the target line API changes.

## Line-to-cubic source-test crosswalk

The exact-tag tests/line/to_curve.rs::convert_line_to_bezier_curve uses endpoints (10,20) and (40,30), expects those endpoints on the cubic, and checks controls near (20,23.33) and (30,26.66) within 0.1. LineV031Tests.SegmentConvertsToCubicWithExpectedControls uses the same segment and endpoint values, with control expectations (19.999,23.333) and (29.998,26.666) within 0.00001. The tighter C# tolerances remain comfortably inside the source bounds; this fixture shows no behavior mismatch.
