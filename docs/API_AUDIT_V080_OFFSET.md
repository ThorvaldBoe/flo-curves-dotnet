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

The finite extreme-width regression `OffsetExtremeWidthOracleV080Tests.FiniteWidthsNearDoubleMaxMatchPinnedRustOffsetVariants` exercises constant widths of `±1.7e308` on a unit line for `offset`, `offset_scaling`, and fixed-sample `offset_lms_sampling`; C# matches the complete Windows/MSVC Rust output exactly. The adaptive `offset_lms_subdivisions` variant did not produce a result within five-second isolated-process watchdogs on either Rust 0.8.0 or .NET 8. Instrumented Rust logs from a disposable archive copy show that huge coordinate ULP differences overflow when squared in `distance_to`; same-sign midpoint estimates can also overflow before halving. This keeps refinement active. The timeout is not proof of nontermination and provides no output-parity assertion; see FLO-007 for the bounded evidence and fixture provenance.

## Curve deformation and source-test map

The published 0.8.0 archive at embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128 also exports `move_point` from `deform.rs`. The four active tests in `tests/bezier/deform.rs` map to direct C# cases: `deform_line_upwards` uses `DeformV0_8_0Tests.MovingStraightLineMidpointPreservesEndpoints` with the exact straight cubic, upward offset, midpoint and endpoint tolerances; `deform_curve_at_halfway_point` maps to `MovingMidpointPreservesEndpointsAndAppliesRequestedOffset`; `deform_curve_at_other_point` maps to `DeformationWorksForAnInteriorParameterOtherThanOneHalf` at `t=0.32`; and `deform_curve_at_many_other_points` maps to `MovingInteriorPointsAcrossParameterRangePreservesEachRequestedOffset` with the same 100 interior parameters and endpoints. The existing caller-selected output-factory test did not exercise a non-built-in input curve; `GenericMovePointAcceptsANonBuiltInInputCurve` now verifies that input type independently from the selected output factory. No arithmetic mismatch was found.

## Active offset source-test crosswalk

The pinned source commit declares 20 active tests in `tests/bezier/offset.rs`. The C# tests use the same source inputs and limits for the quality/error assertions; the 96-case output differential is supplemental and does not replace this test-by-test mapping.

| Rust source tests | C# evidence and disposition |
| --- | --- |
| `offset_overlap_start_point`, `offset_overlap_end_point` | `CurveOffsetQualityV080Tests.OffsetAccuracyMatchesPinnedRustFixtureThresholds`, fixture cases 0 and 1, reproduces the exact control points and source max-error limits 3.5 and 10. |
| `simple_offset_1`–`simple_offset_4` | The same quality test, fixture cases 2–5, uses the exact curves, constant offset 10, and source limits 2, 2, 2, and 10. |
| `simple_offset_5` | The same quality test, fixture cases 6 and 7, covers both the +10 and -2 offsets around the near-cusp curve. As in Rust, the second max-error measurement expects a positive width of 2 despite the negative requested offset; both source limits are preserved. |
| `simple_offset_6` | The same quality test, fixture cases 8 and 9, covers +2 and -10 requested offsets with the source's positive expected widths and limits 2 and 1. |
| `resizing_offset_1`, `resizing_offset_2`, `resize_offset_3` | The same quality test, fixture cases 10–12, reproduces the exact 10-to-40 offset ranges and limits 2, 6, and 15. |
| `move_offset_1` | `CurveOffsetQualityV080Tests.MovingCurveWithCoincidentControlEndpointsProducesOneOffsetSegment` checks the exact line-like cubic, one segment, control-line proximity to both endpoints, and max error `<=1`. |
| `normals_for_line_do_not_meet_at_intersection` | `CurveOffsetEdgeCasesV080Tests.EndpointNormalsOfLineLikeCurveDoNotIntersect` checks the exact curve and that the normalized endpoint-normal rays have no intersection. |
| `offset_lms_sampling_arc_start_tangent`, `offset_lms_sampling_arc_end_tangent`, `offset_lms_sampling_arc_end_point` | `CurveOffsetV080Tests.LmsSamplingKeepsStartTangentAndOffsetsArcEndpoint` checks the start tangent and source-normal endpoint; `CurveOffsetEdgeCasesV080Tests.LmsSampledArcOffsetPreservesEndTangent` checks the end tangent. Both use the source quarter-circle, radius 100, offset 10, 20 samples, and error 0.01. |
| `offset_lms_sampling_arc_fit_single_curve` | `CurveOffsetQualityV080Tests.LooseSamplingToleranceFitsQuarterCircleWithOneCubic` uses the exact quarter-circle, offset, sample count, and error 1, and requires one segment. |
| `offset_lms_subdivision_sampling_arc_start_tangent`, `_end_tangent`, `_end_point` | `CurveOffsetV080Tests.AdaptiveSubdivisionOffsetPreservesArcTangentAndOffsetsEndpoint` checks both endpoint tangents and the offset endpoint for the source quarter-circle and max error 0.01. |

The similarly named `offset_lms_subdivision_sampling_arc_fit_single_curve` is inside a block comment in the source and is not an active Cargo test; it is not counted as a required active assertion. The crosswalk found no missing active assertion or confirmed mismatch in this module. The bounded pathological-offset checklist is complete under FLO-007; native macOS checks remain tracked under FLO-008.

## Supplemental non-finite-control differential

`CurveOffsetVariantsStressV080Tests.ScalingAndLmsVariantsMatchPinnedRustOnNonfiniteControlCoordinates` adds four controls-with-NaN/infinity cases beyond the active source assertions. All three public offset variants return `Some` with one all-NaN cubic for each case, and C# matches the full ordered output. The bounded exact-archive probe and fixture provenance are recorded in the [generator notes](../tests/FloCurves.Tests/Fixtures/Generators/README.md). This supplemental coverage does not imply that non-finite inputs have useful geometry semantics.

## Nonzero tangent-offset callbacks

The public `offset_lms_sampling` and `offset_lms_subdivisions` APIs accept independent normal- and tangent-offset callbacks. `OffsetTangentOracleV080Tests.LmsOffsetVariantsMatchPinnedRustWithVaryingNormalAndTangentCallbacks` now exercises both with the same finite S-shaped inflection curve, normal offset `1+2t`, and tangent offset `-2+4t`. The exact published archive returns six ordered cubics for sampling and four for adaptive subdivisions; C# compares all eight coordinates per cubic against separate Rust outputs. This verifies nonzero tangential behavior on this bounded input, not arbitrary callbacks or geometries. The exact-source generator and fixture hashes are recorded in the generator notes.

## Finite scaling-recursion branches

`OffsetUncoveredBranchesRustOracleTests.V080ScalingSubdividesNonlinearCurveWhenEndpointRaysDoNotMeet` covers the finite arch `(0,0),(0,10),(10,10),(10,0)`, whose endpoint-normal rays are parallel and do not intersect. Unlike the source's line-like no-intersection test, this nonlinear input enters recursive `SubdivideScaling` and emits ten ordered cubics for offsets `2→5`; C# matches the exact published archive output.

`OffsetUncoveredBranchesRustOracleTests.V080ScalingExtremitySubdivisionMatchesPinnedRust` covers `(0,0),(4,0),(9,-1),(10,0)`: the endpoint-normal rays meet at `(0,10)`, their distance ratio is below `0.995`, and the curve has an interior Y extremity at `t=2/3`. This exercises the extremity-driven split path and emits six cubics for offsets `0.25→1.5`. C# matches all ordered coordinates from the published 0.8.0 archive. Rust 1.100.1 Windows/MSVC generators reproduce both fixtures byte-for-byte; Linux/macOS outputs remain unverified.

`OffsetUncoveredBranchesRustOracleTests.V080ScalingMatchesPinnedRustAcrossMidpointAndMaximumDepthRecursion` covers the finite cubic `(0,0),(-169.4190781426879,-198.53312184407136),(3.883437580164582,147.38198318077684),(100,0)` at offsets `0.25→1.5`. A disposable source copy added environment-variable markers, without changing calculations, when the no-interior-extremity midpoint split and the depth-5 fallback at focal-distance ratio below `0.995` were reached. The oracle fixture itself was generated with the unmodified published archive and contains 21 ordered cubics. C# matches all eight coordinates per cubic. This pins these recursion branches for this curve, not general recursion behavior. Native Linux/macOS output remains unverified.

## Scaling focal-distance ratio cutoff

`OffsetUncoveredBranchesRustOracleTests.V080ScalingMatchesPinnedRustAcrossFocalRatioCutoff` brackets the strict `0.995` endpoint focal-distance ratio used by `offset_scaling` with monotone arch curves above, exactly equal to, and below the cutoff. The archive produces one, one, and ten output cubics for offsets `0.25→1.5`. The C# tests verify the ray intersection, absence of interior extrema under the source filter, each ratio relation, and every ordered coordinate. The equality case has a binary64 ratio exactly equal to `0.995`, which stays on the direct-scaling branch. Native Linux Rust 1.100.1 reproduces all 13 rows and numeric fields exactly after newline normalization (canonical output SHA-256 `D23D5CEE874533357FE6A540391BD6280F8F684F6E99CC5934147E9DAC9A066A`); macOS output remains unverified. This is a bounded threshold differential, not a general recursion guarantee.

## Feature-span endpoint clamps

`OffsetFeatureClampOracleV080Tests.ScalingFeatureSplitBoundariesMatchPinnedRust` compares twelve single-inflection cases around the strict `t=0.0001` and `t=0.9999` split limits. In case order, Rust feature parameters are `0.00008000000000097`, `0.00014175968051477`, `0.00009999999999988`, `0.00010000000000021`, exact lower equality `0.00010000000000000`, its immediate predecessor `9.999999999999999e-5`, its immediate successor `0.00010000000000000002`, `0.99988446465835723`, exact upper equality `0.99990000000000001`, and `0.99992000000000036`, followed by the immediate upper-cutoff predecessor `0.9998999999999999` and successor `0.9999000000000001`. The exact published archive produces 15, 18, 17, 18, 1, 1, 2, 18, 17, 12, 9, and 8 ordered cubics; C# preserves the same side-of-threshold decisions and matches all output coordinates within `1e-6`. The end-below feature parameter differs by about `1.7e-11` in C#, but remains safely below `0.9999` and results in the same split. Fixture rerun is byte-identical on Windows/MSVC; native Linux/macOS results are not verified.
The matrix now also includes an exact upper-cutoff equality input. The pinned Rust classifier returns the binary64 value `0.99990000000000001` (the same value as the `0.9999` cutoff literal), and `offset_scaling` follows the strict `<0.9999` condition by keeping one feature section; its output has 17 cubics. The C# feature and full geometry differential pass on this equality case. The adjacent start-boundary cases pin the branch transition, and a canonical cubic pins exact `0.0001` equality and its immediate predecessor/successor. The strict comparison keeps the lower predecessor and equality unsplit (one cubic each) and splits the lower successor (two cubics). At the upper cutoff, the immediate predecessor splits (nine cubics), while equality and the successor remain unsplit (17 and eight cubics).

## Double-inflection parameter near the lower feature clamp

The published 0.8.0 archive is checked with the same two `DoubleInflectionPoint` inputs through both `offset` and `offset_scaling`. Their output counts remain 11 and 12 on either side, respectively, while the fixture compares every ordered coordinate. The branch clamps the early feature parameter below `0.0001` and retains it above the cutoff; keep these results distinct from 0.3.1's legacy offset output.

## Double-inflection parameter near the upper feature clamp

The published 0.8.0 `offset` and `offset_scaling` APIs are checked on the same two upper-cutoff `DoubleInflectionPoint` cases. `offset` returns 5 segments on either side, while `offset_scaling` returns 18 below and 17 above. C# matches each complete ordered output, preserving the separate behavior of both APIs and the feature clamp.

## Tiny-scale repeated-cusp differential

`OffsetSmallScaleRustOracleTests` records the published 0.8.0 archive behavior for repeated-control cusps at scales from `1e-161` through the minimum positive binary64 value. Rust returns finite controls at `1e-162`, then returns NaN controls by `5e-163` as the geometry products underflow; it still returns one cubic. C# is checked against the exact complete output, including NaN positions. This preserves the 0.8.0 source behavior separately from 0.3.1. Native Linux/macOS outputs are unverified.

For the asymmetric cubic `(0,0),(s,4s),(-s,3s),(2s,0)` with offsets `0.1s→0.5s`, the published 0.8.0 archive returns NaN controls at `s=1e-162` and smaller sampled scales, while retaining finite endpoints and one output cubic. The exact per-coordinate cases are preserved in the companion fixture.

For a finite arch translated to `(1e308,-1e308)` with local scale `1e292`, the published 0.8.0 archive and C# both return a single cubic with all eight coordinates NaN at offsets `0.1s→0.5s`. The exact Rust output is fixture-backed and C# asserts every NaN coordinate. This is distinct from the tiny-scale underflow cases.
