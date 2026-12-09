# flo_curves 0.3.1 Curve Walking and Distortion API Audit

## Baseline

This audit uses the exact flo_curves `0.3.1` tag source, commit `fccd933942532562557be2a61a706ebc0a1f1888`. The inspected files are `src/bezier/mod.rs` and the exact tag's `tests/bezier` tree.

## Rust public surface

The `bezier` root declares and re-exports curve, section, basis, subdivision, derivative, tangent, normal, bounds, deformation, fitting, offset, search, solving, overlap, intersection, and characteristics modules. It declares no `walk` or `distort` module, and the tag contains no `src/bezier/walk.rs`, `src/bezier/distort.rs`, `tests/bezier/walk.rs`, or `tests/bezier/distort.rs`. Thus flo_curves 0.3.1 has no public curve-walking or curve/path-distortion functions, iterator types, generic constraints, or edge-case contracts to map.

The adjacent public operation is `bezier::move_point<P, CurveIn, CurveOut>(&CurveIn, t, &offset) -> CurveOut` in `deform.rs`; this is point movement on a single curve, not sampled walking or curve/path distortion. Its four Rust integration tests verify the moved point at `t=0.5`, `t=0.32`, and 100 interior parameters, plus preservation of both endpoints. The existing [0.3.1 offset and deformation audit](API_AUDIT_V031_OFFSET.md) covers that API separately.

## C# mapping and coverage

The versioned namespace correctly has no `FloCurves.V0_3_1.Bezier.CurveWalking` or `CurveDistortion`. `CurveWalking` and `CurveDistortion` are available only under `FloCurves.Supplemental.V0_3_1.Bezier`; those are later-derived conveniences, not implementations of 0.3.1 Rust symbols. Their built-in curve/path signatures and edge behavior therefore do not establish 0.3.1 parity.

`VersionedApiBoundaryTests.CurveWalkingAndDistortionAreNotExposedAs031BaselineApis` verifies this namespace boundary. `BezierUsizeApiV031Tests.BuiltInAndGenericUnevenWalksAcceptNativeSizeCounts` exercises the supplemental uneven-walk count wrappers (zero, negative signed input, and a count wider than `int`), but it is not a Rust differential test. There are no 0.3.1 Rust walking or distortion cases from which to generate focused parity fixtures; none were added. C# point movement behavior remains covered separately by `DeformV0_3_1Tests`.

## Audit result

No 0.3.1 walking/distortion API omission or behavior mismatch exists: these APIs are absent from the pinned Rust baseline and remain outside the versioned C# namespace. This audit makes no production change and does not claim that the supplemental implementations match a later Rust release.
