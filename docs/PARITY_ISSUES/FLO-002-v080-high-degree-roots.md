# FLO-002: 0.8.0 higher-degree Bézier root profiles

**Triage:** bounded coverage gap; no mismatch was found.
**Phase:** resolved for the documented deterministic scope; arbitrary-degree completeness remains unproven.

## Baseline and prior coverage

The implementation baseline is the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`), which pins `roots` 0.0.8. The target is `FloCurves.V0_8_0.Bezier.BezierAlgorithms.FindBezierRoots` and its shared use by nearest-point solving.

Previously checked cases included 2,560 control polygons through degree 24, 15 centered multiplicity profiles, direct degree-24/25 profiles, and six arbitrary-x profiles. This note did not record a confirmed mismatch.

## Resolution

Added a 12-case deterministic, non-centered control-polygon corpus for degrees 25 through 35. Every case is generated independently from the exact published 0.8.0 crate source and pinned `roots` 0.0.8 dependency. Each Rust oracle process had a 20-second limit; all 12 returned. Cases vary scale from `1e-8` through `1e8` and apply positive/negative vertical biases to several profiles so root locations are not centered by construction. The CSV records every input control value and the ordered Rust outputs; C# checks count, order, and each returned coordinate within `1e-6`.

`BezierRootHighDegreeV080Tests.AboveDegree24NonCenteredProfilesMatchPinnedRustResults` passes. This resolves the bounded coverage gap for degrees 25–35 across these profiles only. It does not prove completeness or parity for arbitrary degrees, coefficient families, nonfinite inputs, or non-returning source cases.

**Dependencies:** none. If the shared root routine changes, rerun the nearest-point and arbitrary-degree root suites.

See [the root audit](../API_AUDIT_V080_BEZIER_ROOTS.md), [nearest-point audit](../API_AUDIT_V080_NEAREST_POINT.md), and the [fixture generator notes](../../tests/FloCurves.Tests/Fixtures/Generators/README.md).