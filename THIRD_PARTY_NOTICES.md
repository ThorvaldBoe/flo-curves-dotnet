# Third-party notices and dependency provenance

This repository ports flo_curves 0.3.1 and 0.8.0 from [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves). Both pinned manifests declare Apache-2.0; the target's LICENSE contains the full text. The 0.3.1 pinned manifest and published package file listing are available at [the source commit](https://github.com/Logicalshift/flo_curves/blob/fccd933942532562557be2a61a706ebc0a1f1888/Cargo.toml) and [docs.rs package listing](https://docs.rs/crate/flo_curves/0.3.1/source/). The listing has no bundled license-text file; this target carries the standard Apache-2.0 text and does not represent the 0.8.0 LICENSE as part of the 0.3.1 archive.

## Upstream dependency provenance

| flo_curves baseline | Upstream roots dependency | Declared license | Separate target |
|---|---|---|---|
| 0.3.1 | roots 0.0.6 | BSD-2-Clause | [roots-dotnet](https://github.com/ThorvaldBoe/roots-dotnet) |
| 0.8.0 | roots 0.0.8 | BSD-2-Clause | [roots-dotnet](https://github.com/ThorvaldBoe/roots-dotnet) |

`src/FloCurves/Internal/BezierPointSolver.cs` contains a C# translation of the analytical polynomial root routines from the published roots 0.0.6 and 0.0.8 crate archives. The upstream roots license is preserved in `LICENSES/roots-BSD-2-Clause.txt`; the source code is available at [vorot/roots](https://github.com/vorot/roots). The published archive sources reviewed for quadratic and cubic solving match. The current upstream `v0.0.8` Git tag has a later scaled/Kahan quadratic implementation that is absent from the published roots 0.0.8 archive, which flo_curves 0.8.0 actually resolves. The exact crate archives are retained at `../../baselines/roots-0.0.6.crate` and `../../baselines/roots-0.0.8.crate`; see `PORTING_PLAN.md` for their checksums and the platform-sensitive extreme-scale solver case.

The upstream Rust manifests also name crates such as itertools, smallvec, and ouroboros. No source from those packages is copied into this C# target at this stage. Review any future .NET package dependencies separately.
