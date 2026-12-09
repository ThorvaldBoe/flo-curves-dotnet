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

The Rust tests for the feature-split offset are supplemented by source-derived C# checks: `OffsetRustOracleV031Tests.FeatureSplitOffsetMatchesPinnedRustOutputs` compares complete ordered segment controls, including non-finite values, for the pinned fixture cases; `CurveOffsetCuspRustOracleTests.FeatureSplitOffsetMatchesPinnedRust031InteriorCusp` covers an interior cusp. `OffsetRandomRustOracleTests` compares all generated segments from the fixed-seed 48-curve differential. Windows and Linux oracle outputs for the randomized corpus are recorded as byte-identical in the fixture provenance; macOS output remains unvalidated. `Generic031OffsetDispatchesThroughCustomSections` verifies that generic offset retains the custom input curve through sectioning.

No missing named public offset/deformation operation or generic factory contract was found in this bounded audit. A new stress differential reuses the finite repeated-control interior cusp at scales `1e-6` and `1e6`, then translates variants to coordinates around `1e9` and `1e12`. All four Rust calls complete, and C# matches every ordered output segment within `1e-6`; the output segment counts are 1, 2, 1, and 2. This pins scale-dependent subdivision/output topology without claiming scale invariance. Broader pathological inputs and macOS output comparison remain open in the main parity inventory.

Recheck this inventory against the exact tag when the corresponding versioned C# surface changes.
