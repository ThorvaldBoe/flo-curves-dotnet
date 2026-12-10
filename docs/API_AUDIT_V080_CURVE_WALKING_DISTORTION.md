# flo_curves 0.8.0 Curve Walking and Distortion API Audit

## Baseline

This audit uses the published `flo_curves-0.8.0.crate` archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The inspected modules are `src/bezier/{mod.rs,walk.rs,distort.rs}` and `tests/bezier/{walk.rs,distort.rs}` at that commit. `bezier/mod.rs` re-exports both modules.

## Rust public surface

Curve walking exports `walk_curve_unevenly(curve, num_subdivisions)`, `walk_curve_evenly(curve, distance, max_error)`, the public `EvenWalkIterator::vary_by(distance_iterator)`, and `walk_curve_evenly_map(curve, distance, max_error, map_fn)`. The iterator yields curve sections and retains the final variable step size after the supplied distance iterator ends.

Distortion exports `distort_curve(curve, distort_fn, step_len, max_error) -> Option<Vec<CurveOut>>` and `distort_path(path, distort_fn, step_len, max_error) -> Option<PathOut>`. The curve form is generic over a source `BezierCurve` and a caller-selected `BezierCurveFactory` output. The path form is generic over a source path and output `BezierPathFactory`; its callback receives each point, the built-in cubic currently being processed, and its original parameter.

## C# mapping and behavior review

The C# mapping is in versioned `CurveWalking`, `EvenWalkIterator`, and `CurveDistortion` types. Built-in and generic curve overloads cover the walk functions, mapped walk, and variable steps. `CurveDistortion.DistortCurve` has built-in and generic source/output factory forms. `DistortPath` has built-in and generic path-factory forms. Rust's `Option<Vec<CurveOut>>` maps to a nullable read-only curve list; `Option<PathOut>` maps to nullable built-in paths or `OptionalValue<TPathOut>` for a generic output that may itself be a value type. The path distortion callback receives the same built-in cubic representation used by the Rust source path implementation.

The iterator's Rust `Iterator` and lending `CurveSection` are adapted to C# `IEnumerable` and versioned section values. Rust returns iterator abstractions for uneven and mapped walks; C# likewise returns lazy enumerable sequences. No public named function or iterator operation was found missing in this bounded audit.

## Existing behavioral QA

The Rust integration suite has nine walk cases: uneven subdivision, six even-walk inputs, a point curve, and changing step sizes. `CurveWalkingV080Tests` covers those behaviors and adds pinned adaptive/subdivision length checks. Its variable-step test cycles 10,000 values, so it does not reach the documented finite-iterator exhaustion behavior. Rust distortion has one line-to-sine integration case; `CurveDistortionV080Tests` ports it and checks path-start mapping and the empty-path result. The additional two-cubic oracle case below pins per-segment callback context, local parameter reset, and the complete fitted path output. The added `GenericDistortionOverloadsHonorCurveAndPathFactories` test compares generic and built-in curve outputs, verifies a caller-selected tuple-backed path factory, and checks the generic empty-path result. These Rust cases remain the behavioral oracle for algorithm changes.
A disposable harness built from the published 0.8.0 archive (source commit `59e235e20cf1d2de919d257a9eead53f49671128`) uses the `even_walk_1` curve and finite distances `[1.0, 2.0]`. Rust yields 141 sections: the first two end at parameters `0.03763436431978988` and `0.06594890708816556`; each non-final section's chord is within 0.1 of 1 for the first section and 2 thereafter, then the last section ends at `t=1.0`. `CurveWalkingV080Tests.FiniteVariableStepSequenceKeepsTheLastStepForBothWalkerApis` pins this behavior for both built-in and generic C# overloads. Focused and complete Windows/Linux suites pass.

## Audit result

This is a source/API review plus focused generic-factory QA; it makes no production implementation changes. No missing public API symbol or confirmed behavior gap was found in this bounded audit. Recheck against the pinned archive when changing these versioned APIs.
A pinned two-cubic path uses `(0,0) -> (6,0)` with controls `(2,2),(4,2)`, followed by `(6,0) -> (12,0)` with controls `(8,-2),(10,-2)`. With step length 1, max error 0.25, and vertical displacement `0.1*t*(1-t)*(control1.y+control2.y)`, the original-curve callback receives the first curve for the start mapping plus its nine sample points, then the second curve for its nine points; each segment's local parameter begins at zero and ends at one. Rust returns two fitted segments: `(2.07559093519810611,1.95278449571902013),(3.87905444926826259,2.21180965731872936),(6,0)` and `(8.07559093519809856,-1.95278449571901036),(9.87905444926827236,-2.21180965731873869),(12,0)`. `DistortingEachCubicInAPathMatchesPinnedRustCallbackAndGeometry` compares the callback curve sequence, parameter resets, and all output controls/endpoints. The oracle generator is `distort_path_multisegment_080.rs`.

## Active curve-walk source tests

The pinned source commit has nine active functions in `tests/bezier/walk.rs`; their exact fixtures and assertion intent map as follows:

| Rust test | C# evidence and disposition |
| --- | --- |
| `uneven_walk_1` | `CurveWalkingV080Tests.UnevenWalkDividesTheParameterIntervalAndSupportsMappedResults` uses the same curve and subdivision count, checks all ten parameter intervals, and exercises the mapped API. |
| `even_walk_1` | `CurveWalkingV080Tests.EvenWalkKeepsChordStepsWithinTolerance` uses the exact `FixtureOne`, distance `1`, max error `0.1`, monotone end parameters, final `t=1`, per-chord bound, and total-length error `<4`. |
| `even_walk_2` | The same theory uses the exact second source curve and asserts the same per-chord, endpoint, monotonicity, and total-length conditions. |
| `even_walk_3` | The same theory uses the exact third source curve and asserts the same conditions. |
| `even_walk_4` | The same theory uses the exact fourth source curve and asserts the same conditions. |
| `even_walk_5` | The same theory uses the exact fifth source curve and asserts the same conditions. |
| `even_walk_6` | The same theory uses the exact sixth source curve, distance `2`, max error `0.5`, and total-length error `<16`. |
| `even_walk_point` | `CurveWalkingV080Tests.PointWalkReturnsOneFinalSection` checks the degenerate point curve yields one section spanning `[0,1]`. |
| `varying_walk_1` | `CurveWalkingV080Tests.VaryingWalkUsesEachRequestedStepAndThenKeepsTheLastOne` uses the same curve and repeating `[1,2,3]` step sequence, checking each non-final chord and final `t=1`. **Gap:** C# does not assert the source's total chord-length difference from `curve_length` is `<4`; track this missing bound under FLO-012. |

No runtime mismatch is established. The documented finite-sequence exhaustion probe is supplemental and does not replace the missing `varying_walk_1` total-length assertion.
