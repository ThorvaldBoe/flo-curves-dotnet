# FLO-002: 0.8.0 higher-degree Bézier root profiles

**Triage:** bounded coverage gap; no mismatch is currently confirmed.  
**Phase:** Phase 1 candidate discovery.

## Baseline and current coverage

The implementation baseline is the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`), which pins `roots` 0.0.8. The target is `FloCurves.V0_8_0.Bezier.BezierAlgorithms.FindBezierRoots` and its shared use by nearest-point solving.

Current evidence includes a 2,560-case control-polygon corpus through 25 controls (degree 24), 15 centered multiplicity profiles, direct degree-24/25 cases, and six arbitrary-x profiles. Windows and Linux Rust outputs are compared; no mismatch was found in those bounded samples.

## Gap

The root audit explicitly leaves higher-degree families and non-centered profiles beyond the current degree-24/25 cases unverified. This is additional coverage work, not evidence that the implementation is wrong.

## Phase 2 acceptance

Choose a bounded deterministic set of profiles above the existing degree range and non-centered profiles with known finite behavior. Generate expected ordered outputs from the exact published source with explicit time limits; compare C# counts and ordered parameters to Rust, and record non-returning cases separately. Do not substitute analytic roots for the Rust release output. If a mismatch appears, add the smallest regression and identify whether it affects direct `FindBezierRoots`, nearest-point candidate selection, or both.

**Dependencies:** none known. Any change to the shared root routine must rerun the nearest-point and arbitrary-degree root suites.

See [the root audit](../API_AUDIT_V080_BEZIER_ROOTS.md) and [nearest-point audit](../API_AUDIT_V080_NEAREST_POINT.md).