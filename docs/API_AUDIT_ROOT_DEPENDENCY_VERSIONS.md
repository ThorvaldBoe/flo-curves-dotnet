# roots Dependency-Version and Solver Behavior Audit

## Pinned baselines

| flo_curves baseline | Source identity | Manifest dependency | Crate SHA-256 |
| --- | --- | --- | --- |
| 0.3.1 | Git tag commit `fccd933942532562557be2a61a706ebc0a1f1888` | `roots = 0.0.6` | roots 0.0.6: `84348444BD7AD45729D0C49A4240D7CDC11C9D512C06C5AD1835C1AD4ACDA6DB` |
| 0.8.0 | Published crate, embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128` | `roots = 0.0.8` | flo_curves archive: `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; roots 0.0.8: `082F11FFA03BBEF6C2C6EA6BEA1ACAFAADE2FD9050AE0234AB44A2153742B058` |

The 0.3.1 identity is the exact upstream tag, not the current checkout. The 0.8.0 identity is the published `.crate` archive, not a Git tag. Root-crate hashes identify the cached registry archives used for source comparison.

## Call sites and C# mapping

| Rust use | C# surface | Notes |
| --- | --- | --- |
| 0.3.1 `bezier::solve::solve_basis_for_t` and curve/line intersection call the `roots` quadratic/cubic solvers. | `FloCurves.V0_3_1.Bezier.BezierAlgorithms.SolveBasisForT`, curve point-to-parameter solving and `CurveIntersectsLine`/`CurveIntersectsRay`; internal backend is `RealPolynomialRoots` / `BezierLineIntersection`. | The basis wrapper keeps roots in the inclusive parameter interval, then restores exact endpoints. NaN roots fail its `!(r >= 0 && r <= 1)` predicate and are discarded.
| 0.8.0 `bezier::solve::solve_basis_for_t` and `bezier::intersection::curve_line` use the `roots` quadratic/cubic solvers. | `FloCurves.V0_8_0.Bezier.BezierAlgorithms.SolveBasisForT`, curve point-to-parameter solving and line/ray intersections; internal backend is `RealPolynomialRoots` / `BezierLineIntersection`. | The basis wrapper keeps strict interior roots and restores exact endpoint matches, suppressing nearby duplicates using the release's `1e-6` threshold. The separate 0.8.0 `bezier::roots::find_bezier_roots` is flo_curves' subdivision solver, not the external `roots` crate API; see the versioned roots audit.

The Rust dependency is an implementation detail, not a publicly re-exported API. C#'s polynomial helper is likewise internal. Root ordering and numerical corner cases matter through the public parameter and intersection operations, but the dependency version alone does not define those wrappers' endpoint policy.

## Differential evidence

`PolynomialRootRandomOracleTests.RandomQuadraticAndCubicRootsMatchPublishedRootsArchives` compares 1,024 deterministic quadratic/cubic rows against both roots releases. `WideScaleAndNearDegenerateCasesPreserveRootCountsAndReliableValues` checks another 1,024 scale and near-degenerate rows. The two Rust output columns agree on root count and ordered values in these corpora, including their repeated-root and near-repeated-root cases. `PointSolverV031Tests.RepeatedAndNearRepeatedScalarRootsMatchRoots006` and `PointSolverV080Tests.RepeatedAndNearRepeatedScalarRootsMatchRoots008` additionally pin double, triple, endpoint, no-real-root, and two-near-root cases at the flo_curves wrapper level. These existing checks found no cross-version quadratic/cubic behavior gap.

One wrapper discrepancy was found for the bounded exceptional input `SolveBasisForT(NaN, 0, 0, 0, 1)`. The published 0.8.0 archive's `solve_basis_for_t` retains only values satisfying `root > 0 && root < 1`, so its result is empty. C# previously removed roots only when `root <= 0 || root >= 1`; both comparisons are false for NaN, allowing the unordered solver result through. The 0.8.0 wrapper now removes roots unless both strict comparisons hold, matching Rust. The 0.3.1 wrapper already discards NaNs through its inclusive-range predicate. `RootExceptionalInputParityTests.BasisRootFilteringDiscardsNonFiniteRootsLikeThePinnedSources` checks both versioned C# APIs against the 0.8.0 Rust oracle fixture; the Rust generator is `tests/FloCurves.Tests/Fixtures/Generators/root_filter_exception_oracle_080.rs`.

This audit does not claim general behavior for arbitrary NaN/infinite polynomial coefficients or unsafe root-finder inputs. The regression exercises only the finite-time NaN-control case above. The source archives and tag were left unchanged.
