# Versioned Bézier curve-length contracts

## Baselines and API mapping

| Baseline | Rust public operation | C# surface | Contract |
| --- | --- | --- | --- |
| 0.3.1 tag `fccd933942532562557be2a61a706ebc0a1f1888`; `roots` 0.0.6 | `BezierCurve::estimate_length(max_t: f64) -> f64` | `V0_3_1.Bezier.IBezierCurve.EstimateLength(double)` and `Curve<TPoint>.EstimateLength(double)` | Fixed 16-subdivision sample over the parameter interval from 0 toward `max_t`. It adds the 15 successive chords through `15/16 * max_t`; there is no final chord to `max_t`. Values below 0 or above 1 are not clamped. |
| Published 0.8.0 archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; `roots` 0.0.8 | `curve_length(curve, max_error)` plus trait default `estimate_length()` at `0.01` | `V0_8_0.Bezier.CurveLength(maxError)`, `EstimateLength(maxError)`, and parameterless `EstimateLength()` | Adaptive estimate of the whole curve using chord/control-polygon bounds and a stack of half-sections. Each split halves its error budget. At `max_error <= 1e-12`, the source accepts the current section immediately; positive infinity also accepts the initial section. |

These are separate contracts despite the shared `EstimateLength` spelling in C#. The 0.3.1 argument is a parameter limit; the 0.8.0 argument is an error tolerance. The C# 0.8.0 `CurveLength` and `EstimateLength(maxError)` adapt the same Rust `curve_length` operation, while parameterless `EstimateLength()` maps the Rust default.

## Differential coverage

`CurveLengthV031Tests.EstimateLengthMatchesPinnedRustForParameterBoundariesAndDegenerateCurve` compares the exact-tag fixture for `max_t = 0, 0.5, 1, 1.5, -0.5`, plus a degenerate point curve. This covers the fixed-sampling endpoint omission, partial interval, extrapolation, negative parameter traversal, and degenerate result.

`CurveWalkingV080Tests.AdaptiveLengthMatchesPinnedRustOutputs` compares five release-source curves, including a degenerate point, at error tolerance `0.5` and also compares a 1,000-subdivision chord sum. `CurveLengthV080BoundaryTests.AdaptiveLengthMatchesPinnedRustAtErrorThresholdAndExceptionalBoundaries` adds negative, zero, the representable values immediately below/at/above `1e-12`, and positive infinity. On its fixed cubic, values at or below the source cutoff and positive infinity return the coarse estimate `2`; the next representable value above the cutoff subdivides and returns the refined value recorded in the pinned fixture. The C# aliases are checked against one another.

The 0.8.0 boundary oracle is generated from the published archive above with Rust 1.100.1 in offline Windows/MSVC and Linux runs. The fixture records the Windows/MSVC values; the same cases were also generated on Linux, and the focused C# regression passes on both hosts. The archive is extracted to a disposable directory; only unused dev dependencies are removed and the external generator is registered there. NaN is intentionally excluded: with a NaN error budget, both source comparisons that accept or subdivide fail, so the algorithm cannot reach its normal termination condition. No production change was made.

## 0.8.0 active source-test map

At source commit `59e235e20cf1d2de919d257a9eead53f49671128`, the declared `tests/bezier/length.rs` module contains five active tests and no ignored tests:

| Rust test | Assertion intent | C# coverage |
| --- | --- | --- |
| `measure_point_length` | For a point curve, adaptive length agrees with the 1,000-step uneven-walk sum within 1.0 and remains below 0.1. | `CurveWalkingV080Tests.AdaptiveLengthMatchesPinnedRustOutputs`, case 0, compares the pinned adaptive and subdivision outputs and checks the point-length bound. |
| `measure_length_1` through `_4` | Four exact cubic inputs; compare adaptive length with the 1,000-step uneven-walk sum within 1.0. | The same C# theory, cases 1 through 4, checks both pinned lengths and the source tolerance. |

No active assertion in the 0.8.0 `length.rs` module remains unmapped. The 0.3.1 tag has no `tests/bezier/length.rs`; its distinct fixed-step `EstimateLength(max_t)` boundary cases are covered by `CurveLengthV031Tests` and described above.
