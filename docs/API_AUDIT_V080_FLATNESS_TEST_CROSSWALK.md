# flo_curves 0.8.0 flatness test crosswalk

## Source identity and inventory

The test source is `tests/bezier/flatness_tests.rs` at the source commit embedded with the published 0.8.0 archive: `59e235e20cf1d2de919d257a9eead53f49671128` (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, manifest dependency `roots` 0.0.8). The module is declared from `tests/bezier/mod.rs` and contains **2 active tests and 0 ignored tests**.

## Active tests mapped by assertion intent

| Rust test | Assertion | C# counterpart |
| --- | --- | --- |
| `line_is_flat_1` | Convert the straight line from `(100,100)` to `(1234,5678)` to a Bézier curve and assert `flatness < 1e-6` | `CurveFlatnessV080Tests.LineSegmentCurveHasZeroFlatness` uses the same endpoints and collinear one-third/two-third control points, then applies the same tolerance |
| `line_is_flat_2` | Construct the cubic with controls equal to its start and end points and assert `flatness < 1e-6` | `CurveFlatnessV080Tests.CubicWithControlsOnItsEndpointLineHasZeroFlatness` uses the same points and tolerance |

The focused [curve-core audit](API_AUDIT_V080_CURVE_CORE.md) records `BezierCurve2D::flatness` as a 0.8.0-only blanket trait method. No active assertion in this source file remains unmapped and no distinct behavior mismatch was identified.
