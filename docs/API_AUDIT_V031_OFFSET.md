# flo_curves 0.3.1 Offset and Deformation API Audit

## Baseline and exports

This audit uses the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. `src/bezier/mod.rs` re-exports `normal::*`, `deform::*`, and `offset::*`, so the source-level public operations reviewed here are `NormalCurve`, `Normalize`, `move_point`, and `offset`.

## Rust public surface

`NormalCurve: BezierCurve` exposes `tangent_at_pos(t)` and `normal_at_pos(t)`. A blanket implementation is available for every `BezierCurve` whose point implements `Normalize`; `Normalize` is implemented for `Coordinate2D` and produces the counterclockwise perpendicular. These methods return the curve point type, with zero vectors for point curves as documented in the trait.

`offset<Curve: BezierCurveFactory + NormalCurve>(&Curve, initial_offset, final_offset) -> Vec<Curve>` requires `Curve::Point: Normalize + Coordinate2D`. It returns the same curve type accepted as input. The public algorithm splits at curve features, subdivides unsafe spans, then approximates each offset section. Its private safety and simple-offset helpers are not public API.

`move_point<CurveOut: BezierCurveFactory>(&impl BezierCurve<Point=CurveOut::Point>, t, &offset) -> CurveOut` moves the point at parameter `t`, recomputes the two controls, preserves the endpoints, and permits an output factory distinct from the input curve implementation.

## C# mapping and adaptations

`FloCurves.V0_3_1.Bezier.CurveGeometryExtensions` exposes generic `NormalAtPos`/`ToNormal` operations for the library's 2D vector point types. Built-in `Curve<TPoint>` conveniences coexist with generic APIs.

`CurveOffset.Offset<TCurve,TPoint>` accepts and returns the same `TCurve`, constrained by `IBezierCurveFactory<TCurve,TPoint>` and `TPoint : struct, IVectorCoordinate2D<TPoint>`. Its implementation keeps the caller's curve implementation through feature classification, sections, and output construction. This maps the source's same-type return and the 2D `Normalize`/`Coordinate2D` constraints; `NormalCurve` is a Rust blanket implementation rather than a separately implemented C# interface.

`CurveDeformation.MovePoint<TCurveIn,TCurveOut,TPoint>` accepts any `IBezierCurve<TCurveIn,TPoint>` and a separately selected `IBezierCurveFactory<TCurveOut,TPoint>`, constrained to `struct, ICoordinate<TPoint>`. The built-in `Curve<TPoint>` overload is a convenience wrapper. Rust `Option`/collection shapes are not involved in these two operations: C# returns `IReadOnlyList<TCurve>` for offset and `TCurveOut` for point movement.

## Existing behavioral QA and audit result

The Rust tests for the feature-split offset are supplemented by source-derived C# checks: `OffsetRustOracleV031Tests.FeatureSplitOffsetMatchesPinnedRustOutputs` compares complete ordered segment controls, including non-finite values, for the pinned fixture cases; `CurveOffsetCuspRustOracleTests.FeatureSplitOffsetMatchesPinnedRust031InteriorCusp` covers an interior cusp. `OffsetRandomRustOracleTests` compares all generated segments from the fixed-seed 48-curve differential. Windows and Linux oracle outputs for the randomized corpus are recorded as byte-identical in the fixture provenance; macOS output remains unvalidated. `Generic031OffsetDispatchesThroughCustomSections` verifies that generic offset retains the custom input curve through sectioning. `DeformV0_3_1Tests` exercises point movement at several parameters.

No missing named public offset/deformation operation or generic factory contract was found in this bounded audit. A new stress differential reuses the finite repeated-control interior cusp at scales `1e-6` and `1e6`, then translates variants to coordinates around `1e9` and `1e12`. All four Rust calls complete, and C# matches every ordered output segment within `1e-6`; the output segment counts are 1, 2, 1, and 2. This pins scale-dependent subdivision/output topology without claiming scale invariance. Broader pathological inputs and macOS output comparison remain open in the main parity inventory.

Recheck this inventory against the exact tag when the corresponding versioned C# surface changes.
