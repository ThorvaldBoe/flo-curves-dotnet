# Third-party notices and dependency provenance

This repository ports flo_curves 0.3.1 and the published 0.8.0 crate from [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves), with a consumer-scoped fitting update from the published 0.8.1 crate. All three releases declare Apache-2.0; the target's LICENSE contains the full text. The 0.3.1 pinned manifest and published package file listing are available at [the source commit](https://github.com/Logicalshift/flo_curves/blob/fccd933942532562557be2a61a706ebc0a1f1888/Cargo.toml) and [docs.rs package listing](https://docs.rs/crate/flo_curves/0.3.1/source/). The 0.8.0 and 0.8.1 published package listings are at [docs.rs 0.8.0](https://docs.rs/crate/flo_curves/0.8.0/source/) and [docs.rs 0.8.1](https://docs.rs/crate/flo_curves/0.8.1/source/). The 0.3.1 listing has no bundled license-text file; this target carries the standard Apache-2.0 text and does not represent the 0.8.0 or 0.8.1 LICENSE files as part of the 0.3.1 archive.

The common consumer fitting API is `FloCurves.V0_8_1.Bezier.CurveFitting`. Its implementation follows the published 0.8.1 `src/bezier/fit.rs` fitting delta only; see [`docs/API_AUDIT_V081_CURVE_FITTING.md`](docs/API_AUDIT_V081_CURVE_FITTING.md). The published 0.8.1 crate checksum recorded in the crates.io index is `5937462c05a3c43fecd2b0402b995b92888a35cc7dd6ca39306094c9b60a32fd`; the 0.8.1 inputs were inspected from docs.rs' versioned source. No upstream Rust checkout was modified.

## Upstream dependency provenance

| flo_curves baseline | Upstream roots dependency | Declared license | Separate target |
|---|---|---|---|
| 0.3.1 | roots 0.0.6 | BSD-2-Clause | [roots-dotnet](https://github.com/ThorvaldBoe/roots-dotnet) |
| 0.8.0 | roots 0.0.8 | BSD-2-Clause | [roots-dotnet](https://github.com/ThorvaldBoe/roots-dotnet) |
| 0.8.1 fitting update | roots 0.0.8 | BSD-2-Clause | [roots-dotnet](https://github.com/ThorvaldBoe/roots-dotnet) |

`src/FloCurves/Internal/BezierPointSolver.cs` contains a C# translation of the analytical polynomial root routines from the published roots 0.0.6 and 0.0.8 crate archives. The upstream roots license is preserved in `LICENSES/roots-BSD-2-Clause.txt`; the source code is available at [vorot/roots](https://github.com/vorot/roots). The published archive sources reviewed for quadratic and cubic solving match. The current upstream `v0.0.8` Git tag has a later scaled/Kahan quadratic implementation that is absent from the published roots 0.0.8 archive, which flo_curves 0.8.0 actually resolves. The exact crate archives are retained at `../../baselines/roots-0.0.6.crate` and `../../baselines/roots-0.0.8.crate`; see `PORTING_PLAN.md` for their checksums and the platform-sensitive extreme-scale solver case.

The upstream Rust manifests also name crates such as itertools, smallvec, and ouroboros. No source from those packages is copied into this C# target at this stage. Review any future .NET package dependencies separately.
