# flo_curves 0.3.1 Offset and Deformation API Audit

## Baseline and exports

This audit uses the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. `src/bezier/mod.rs` re-exports `normal::*`, `deform::*`, and `offset::*`, so the source-level public operations reviewed here are `NormalCurve`, `Normalize`, `move_point`, and `offset`.

## Rust public surface

`NormalCurve: BezierCurve` exposes `tangent_at_pos(t)` and `normal_at_pos(t)`. A blanket implementation is available for every `BezierCurve` whose point implements `Normalize`; `Normalize` is implemented for `Coordinate2D` and produces the counterclockwise perpendicular. These methods return the curve point type, with zero vectors for point curves as documented in the trait.

`offset<Curve: BezierCurveFactory + NormalCurve>(&Curve, initial_offset, final_offset) -> Vec<Curve>` requires `Curve::Point: Normalize + Coordinate2D`. It returns the same curve type accepted as input. The public algorithm splits at curve features, subdivides unsafe spans, then approximates each offset section. Its private safety and simple-offset helpers are not public API.

`move_point<P: Coordinate, CurveIn: BezierCurve<Point=P>, CurveOut: BezierCurveFactory<Point=P>>(&CurveIn, t: f64, &P) -> CurveOut` is the only named public item in `deform.rs`. The module itself is private and `bezier/mod.rs` glob-re-exports this function. It uses de Casteljau intermediates to translate the curve point at `t`, recomputes both controls through `CurveOut::from_points`, and retains the input endpoints. The input curve type and output factory type are independent, sharing only point type `P`. The implementation does not validate the parameter range and divides by both `t` and `t - 1`; the upstream tests explicitly sample only interior values, so finite controls at `t=0` or `t=1` are not a promised behavior.

## C# mapping and adaptations

`FloCurves.V0_3_1.Bezier.CurveGeometryExtensions` exposes generic `NormalAtPos`/`ToNormal` operations for the library's 2D vector point types. Built-in `Curve<TPoint>` conveniences coexist with generic APIs.

`CurveOffset.Offset<TCurve,TPoint>` accepts and returns the same `TCurve`, constrained by `IBezierCurveFactory<TCurve,TPoint>` and `TPoint : struct, IVectorCoordinate2D<TPoint>`. Its implementation keeps the caller's curve implementation through feature classification, sections, and output construction. This maps the source's same-type return and the 2D `Normalize`/`Coordinate2D` constraints; `NormalCurve` is a Rust blanket implementation rather than a separately implemented C# interface.

`CurveDeformation.MovePoint<TCurveIn,TCurveOut,TPoint>(TCurveIn, double, TPoint)` accepts `TCurveIn : IBezierCurve<TCurveIn,TPoint>`, `TCurveOut : IBezierCurveFactory<TCurveOut,TPoint>`, and `TPoint : struct, ICoordinate<TPoint>`. This maps `CurveIn: BezierCurve<Point=P>`, `CurveOut: BezierCurveFactory<Point=P>`, and `P: Coordinate`; C#'s self-typed interfaces model Rust's associated point type, and the struct constraint approximates its `Copy` requirement. The built-in `Curve<TPoint>` overload is an extra convenience wrapper. Its arithmetic follows the same interior-parameter formula and has no explicit endpoint/range validation. Rust `Option`/collection shapes are not involved in these operations: C# returns `IReadOnlyList<TCurve>` for offset and `TCurveOut` for point movement.

## Existing behavioral QA and audit result

The active tag tests in `tests/bezier/deform.rs` map as follows:

| Rust test | Assertions | C# test |
| --- | --- | --- |
| `deform_line_upwards` | At `t=0.5`, displacement is `(0,4)` within `0.01`; both endpoints stay within `0.01`. | `DeformV0_3_1Tests.MovingStraightLineMidpointUpwardPreservesEndpoints`. |
| `deform_curve_at_halfway_point` | At `t=0.5`, displacement is `(3,4)` within `0.01`; both endpoints are preserved within `0.01`. | `DeformV0_3_1Tests.MovingMidpointPreservesEndpointsAndAppliesRequestedOffset`. |
| `deform_curve_at_other_point` | Repeats the `(3,4)` movement and endpoint checks at `t=0.32`. | `DeformV0_3_1Tests.DeformationWorksForAnInteriorParameterOtherThanOneHalf`. |
| `deform_curve_at_many_other_points` | 100 interior parameters from `0.05` through `0.941`; move by `(6,-4)` and check displacement and endpoints within `0.01`. The test comment explicitly excludes `t=0` and `t=1`. | `DeformV0_3_1Tests.MovingInteriorPointsAcrossParameterRangePreservesEachRequestedOffset` uses the same loop and assertions. `GenericMovePointUsesTheCallerSelectedOutputFactory` adds a custom output-factory test beyond the Rust cases. |

The exact tag's active test root is `tests/bezier/mod.rs`. It includes `deform.rs`, whose four tests are mapped above, but declares no offset test module and contains no direct assertion of `offset`. Thus the feature-split offset behavior below is project-added differential coverage generated from the pinned implementation, rather than a port of an upstream offset test.

| C# source-derived offset check | Pinned Rust input/oracle | Compared behavior |
| --- | --- | --- |
| `OffsetRustOracleV031Tests.FeatureSplitOffsetMatchesPinnedRustOutputs` | `Fixtures/Generators/offset_oracle_031.rs` and `offset-oracle-0.3.1-windows.csv` | Four curves: line-like, arch, S-curve, and closed loop; linearly varying endpoint offsets 3 to 17. Compares ordered output segment count and all eight coordinates per segment, preserving NaN and infinity semantics. |
| `CurveOffsetCuspRustOracleTests.FeatureSplitOffsetMatchesPinnedRust031InteriorCusp` | `Fixtures/Generators/cusp_offset_oracle_031.rs` and `cusp-offset-0.3.1.csv` | Repeated-control interior cusp; compares status, output count, and complete ordered cubic controls. |
| `OffsetRandomRustOracleTests.FeatureSplitOffsetMatches048Seeded031Curves` | `Fixtures/Generators/offset_random_oracle_031.rs`, shared seeded inputs, and `curve-offset-random-0.3.1-windows.csv` | 96 deterministic finite curves and varying endpoint offsets; compares each ordered segment and its complete controls. Rust Windows and Linux outputs match exactly for all 271 segment rows; macOS is unvalidated. |
| `OffsetRepeatedCuspStressV031Tests.RepeatedCuspOffsetMatchesPinnedRustAcrossScalesAndTranslations` | `Fixtures/Generators/offset_repeated_cusp_scales_oracle_031.rs` and `offset-repeated-cusp-stress-0.3.1.csv` | Repeated cusp at small/large scale and large translations; compares ordered segment count and all controls. |
| `OffsetEdgeInputsRustOracleV031Tests.DegenerateAndNonFiniteOffsetInputsMatchPinnedRustOutputs` | `Fixtures/Generators/offset_edge_oracle_031.rs` and `offset-edge-0.3.1-windows.csv` | Nine deterministic cases: zero/negative offsets, NaN and signed-infinity initial/final offsets on a finite line-like cubic, and a constant point curve with zero offsets. Compares the one-segment topology and all eight controls with explicit NaN/signed-infinity checks. |
| `CurveOffsetV031Tests.OffsetRejectsNonFiniteCurveCoordinatesBeforeSubdivision` | Direct C# input matrix | Six cases place NaN, positive infinity, or negative infinity in either interior control or an endpoint. Both concrete and generic offset entry points throw `ArgumentException` with parameter `curve` before subdivision. This documents the C# fail-fast policy for unsupported non-finite curve coordinates; it does not claim equivalence to the exact Rust process abort/non-return behavior. |
| `OffsetUncoveredBranchesRustOracleTests.V031ParallelEndpointNormalLinesMatchPinnedRustFallback` | `Fixtures/Generators/offset_parallel_endpoint_normals_oracle_031.rs` and `offset-parallel-endpoint-normals-0.3.1-rust.csv` | The `(0,0),(0,10),(10,10),(10,0)` arch has parallel endpoint-normal lines. With offsets `2→5`, the exact tag takes the simple-offset movement fallback and emits one ordered cubic; C# matches all eight coordinates. |
| `OffsetUncoveredBranchesRustOracleTests.V031ChordBoundarySafetySubdivisionMatchesPinnedRust` | `Fixtures/Generators/offset_chord_boundary_safety_oracle_031.rs` and `offset-chord-boundary-safety-0.3.1-rust.csv` | The first control `(4,0)` lies exactly on the endpoint chord while the second is below it. This exercises the safety check's `signum(0)` versus negative-side split; offsets `0.25→1.5` produce two ordered cubics matching the exact tag. |

`CurveOffsetV031Tests` adds analytic checks for constant and varying line offsets and connected curved output. `Generic031OffsetDispatchesThroughCustomSections` exercises the custom curve's sectioning factory. Neither is an upstream assertion; they supplement the pinned-output comparisons with local geometry and generic-dispatch checks. No missing offset API call shape or currently uncovered stable assertion from the active Rust test tree was found. The Rust offset implementation and its dependency baseline remain tag `fccd933942532562557be2a61a706ebc0a1f1888` and roots 0.0.6; these oracle generators do not modify that source.

No missing named public offset/deformation operation or generic factory contract was found in this bounded audit. A new stress differential reuses the finite repeated-control interior cusp at scales `1e-6` and `1e6`, then translates variants to coordinates around `1e9` and `1e12`. All four Rust calls complete, and C# matches every ordered output segment within `1e-6`; the output segment counts are 1, 2, 1, and 2. This pins scale-dependent subdivision/output topology without claiming scale invariance.

The pathological-offset follow-up adds bounded non-finite endpoint-offset cases and a constant point curve. The source's safety subdivision is performed before offsets are applied and depends only on the finite input curve; these candidates completed in the pinned Rust run. All nine outputs have one segment and C# matches every coordinate, including NaN and signed infinity. Non-finite curve coordinates are a separate invalid-input class: the 0.3.1 C# implementation now rejects them before subdivision with `ArgumentException`, for both public overload shapes, while finite-curve non-finite offset distances retain the behavior above. This is a deliberate fail-fast policy rather than process-level Rust terminal-behavior emulation. Oracle provenance for the offset-distance cases is Rust 1.100.1, tag `fccd933942532562557be2a61a706ebc0a1f1888`, roots 0.0.6; fixture hash is recorded in the generator README. macOS oracle output remains unvalidated.

Recheck this inventory against the exact tag when the corresponding versioned C# surface changes.

## Endpoint-normal intersection branch

The exact 0.3.1 offset algorithm has a branch that rescales a simple offset around the intersection of the finite unit normal segments. The safe concave cubic `(0,0), (0.18,-0.24), (0.62,-0.24), (0.8,0)` has endpoint normal segments that cross at `(0.4,0.3)`, inside both segments; its control points remain on the same side of the chord and the safety check accepts one section. Three offset profiles (`2→2`, `2→6`, and `-2→3`) exercise constant, varying, and sign-crossing distances. The pinned Windows/MSVC Rust 1.100.1 oracle emits one segment in all three cases. The C# test compares segment order and all eight coordinates against the complete fixture and passes. This is source-derived branch coverage, not an upstream test. Native Linux/macOS output remains unverified; the bounded FLO-007 checklist is complete, and native macOS validation is tracked under FLO-008.

## Feature-span endpoint clamps

`OffsetFeatureClampOracleV031Tests.LmsFeatureSplitBoundariesMatchPinnedTag` calls the 0.3.1 public `offset` API, which uses LMS sampling, at the exact predecessor/equality/successor values for both single-inflection clamps. The lower outputs have 14, 14, and 10 cubics; the upper outputs have 2, 1, and 1. C# matches every ordered segment and asserts exact binary64 feature parameters. This behavior is version-specific: the matching 0.8.0 inputs go through `offset_scaling`, whose outputs have 1/1/2 cubics around the lower cutoff and 9/17/8 around the upper cutoff. Keep each baseline and algorithm separate.
## Double-inflection parameter near the lower feature clamp

The exact 0.3.1 `offset` oracle exercises two `DoubleInflectionPoint` cases with the second parameter on opposite sides of `0.0001` and the other at `0.5`. The source reports `9.899999999998799e-5` and `0.00010100000000001774`; output changes from 7 to 8 ordered cubics. C# matches both full outputs. This extends the single-inflection cutoff audit to the separate double-feature branch.

## Double-inflection parameter near the upper feature clamp

The exact 0.3.1 `offset` oracle checks two `DoubleInflectionPoint` cases with first parameters `0.9998990000000001` and `0.9999009999999999`, around the `0.9999` endpoint clamp, and a second parameter near `0.5`. Both return 3 cubics; C# matches all ordered coordinates. This complements the lower-cutoff double-inflection cases.

## Tiny-scale repeated-cusp differential

`OffsetSmallScaleRustOracleTests` records the exact tag behavior for repeated-control cusps at scales from `1e-161` through the minimum positive binary64 value. Rust 0.3.1 returns one cubic throughout; between `1e-162` and `5e-163` its offset controls collapse to the cusp coordinates as intermediate products underflow. The fixture records every coordinate and is compared exactly by C#. This is a source-observed limit for this input family, not a generalized scale-invariance rule. Native Linux/macOS outputs are unverified.

The same versioned sweep also covers the asymmetric cubic `(0,0),(s,4s),(-s,3s),(2s,0)` with offsets `0.1s→0.5s`, extending through `s=5e-324`. The 0.3.1 output remains finite at every sampled scale, including the minimum positive binary64 input. Exact geometry is recorded by the companion oracle fixture; this remains an input-specific observation.

A finite arch translated to `(1e308,-1e308)` with local scale `1e292` produced no output in the exact Rust 0.3.1 oracle or the C# child process within four seconds. Each process was terminated by its parent watchdog. This is a bounded terminal-behavior observation only; it does not establish nontermination or geometrical mismatch.
