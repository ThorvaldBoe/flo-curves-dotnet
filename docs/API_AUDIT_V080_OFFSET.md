# flo_curves 0.8.0 Curve Offset API Audit

## Baseline and public surface

This bounded audit uses the published flo_curves 0.8.0 archive, SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841. Its embedded VCS source commit is 59e235e20cf1d2de919d257a9eead53f49671128, with roots 0.0.8.

The archive keeps four offset modules private in src/bezier/mod.rs and re-exports their public items. The public functions are offset, offset_scaling, offset_lms_sampling, and offset_lms_subdivisions. The first two return Vec<Curve> and accept initial/final normal offsets. offset uses LMS sampling with 32 subdivisions and 0.1 maximum error; offset_scaling uses feature spans and focal scaling. The latter two accept normal- and tangent-offset callbacks. offset_lms_sampling also accepts a u32 subdivision count and maximum fitting error, returning None below two subdivisions; offset_lms_subdivisions accepts SubdivisionOffsetOptions and returns an optional fitted sequence. The options default to three initial subdivisions, minimum distance 0.1, maximum distance 30, and maximum error 1.

## C# mapping

FloCurves.V0_8_0.Bezier.CurveOffset exposes Offset, OffsetScaling, OffsetLmsSampling, and OffsetLmsSubdivisions on built-in curves, with generic factory overloads for the fitting variants. SubdivisionOffsetOptions maps the Rust configuration. C# returns IReadOnlyList values, and nullable lists represent Rust Option<Vec<Curve>> for the two adaptive fitting functions. The convenience Offset method preserves the Rust default 32 samples and 0.1 error.

## Behavioral QA

Existing coverage includes a 96-case seeded differential for all four offset algorithms, 13 quality-threshold cases, and a pinned interior-cusp differential for offset, scaling, LMS sampling, and subdivisions.

The additional five-case oracle covers coordinates at 1e-8 and 1e8 scales, a 1e9 translation, near-cusp controls, and repeated controls with a signed offset range crossing zero. It compares complete ordered segments and all eight endpoint/control coordinates. Segment counts are 1, 124, 36, 3, and 1. C# matches the pinned Windows Rust 1.100.1 output with case-specific absolute tolerances from 1e-14 to 1e-4. Fixture and generator provenance are recorded in tests/FloCurves.Tests/Fixtures/Generators/README.md. The focused test and full Windows/Linux C# suites pass.

No mismatch or production change was indicated by the original bounded matrix. The seeded differential now has 96 inputs for both baselines: the original 48 random shapes, 16 scale/translation patterns, and 32 independent-seed cases covering four coordinate scales, translated coordinates, near-linear/repeated/closed-loop/high-curvature shapes, and offsets up to four times the shape scale. The exact 0.3.1 tag and the published 0.8.0 archive oracles produce 271 and 3,689 ordered segment rows, respectively. Rust 1.100.1 Windows and Linux outputs match exactly for every row in both baselines. The focused C# differential and full 1,731-test Release suites pass on Windows and Linux. macOS output comparison and additional pathological offset families remain open.

## Curve deformation and source-test map

The published 0.8.0 archive at embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128 also exports `move_point` from `deform.rs`. The three active assertions in `tests/bezier/deform.rs` map to `DeformV0_8_0Tests.MovingMidpointPreservesEndpointsAndAppliesRequestedOffset`, `DeformationWorksForAnInteriorParameterOtherThanOneHalf`, and `MovingInteriorPointsAcrossParameterRangePreservesEachRequestedOffset`. The existing caller-selected output-factory test did not exercise a non-built-in input curve; `GenericMovePointAcceptsANonBuiltInInputCurve` now verifies that input type independently from the selected output factory. No arithmetic mismatch was found.
