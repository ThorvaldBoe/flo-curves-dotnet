# flo_curves API differences: pinned Bézier core

This is a partial, source-based inventory for Bézier derivatives, tangents/normals, bounds, sections, search, parameter solving, and curve-line intersections at the pinned commits. It does not claim full crate API coverage.

| Surface | 0.3.1 | 0.8.0 | C# handling |
|---|---|---|---|
| Cubic/quadratic derivative helpers | `derivative4`, `derivative3`, `derivative2` | Same helpers | Separate versioned algorithm surfaces use a shared internal formula; each baseline has parity tests. |
| Arbitrary-degree derivative | Not present in the pinned module | Adds `derivative_n` | Exposed only from `FloCurves.V0_8_0.Bezier.BezierAlgorithms.DerivativeN`. |
| `Tangent` calculator | Cubic derivative cached; evaluates it with quadratic de Casteljau | Same | Separate `Tangent<TPoint>` types preserve the version namespaces. The cached tangent calculator does not endpoint-adjust in either Rust baseline. |
| Curve tangent/normal at exact endpoints | Evaluates the derivative at the supplied `t` | Replaces exact `0` by `f64::EPSILON` and exact `1` by `1.0 - f64::EPSILON` before evaluation | 0.3.1 and 0.8.0 keep separate curve methods/extensions. The C# constant uses the IEEE-754 binary64 epsilon (`2.2204460492503131e-16`), not .NET `double.Epsilon` (the smallest positive subnormal). |
| Normal direction | 2D normal is `(-tangent.y, tangent.x)`; magnitude is not normalized | Same direction and magnitude rule | `NormalAtPos` returns the unnormalized perpendicular. |
| Curve sections | Both use affine `t` remapping and cached de Casteljau control points; subsection mappings stay relative to the original curve | Same | Separate versioned `CurveSection<TPoint>` surfaces and source-fixture tests. |
| Curve extremities and exact bounding box | Quadratic derivative roots plus the source's second-derivative roots; evaluate extrema and endpoints | Same implementation | Shared internal algorithm, with baseline APIs and fixtures kept separate. |
| Curve-line/ray intersections | Endpoint slop only clamps a nearby root if the curve endpoint is within `1e-8` of the line | Uses `SMALL_DISTANCE` (0.001) for endpoint proximity and the same ±0.01 parameter slop | Both expose ray and finite-segment results; separate versioned tolerance policies are tested. |
| Curve walking | No `walk.rs` module or walk functions in this baseline | Adds equal-t section walking, approximate equal-chord walking, variable step sizes, and mapped walking | Implemented only under `FloCurves.V0_8_0.Bezier.CurveWalking`; 0.8.0 source fixtures cover six curved cases, stationary curves, uneven intervals, and varying steps. |
| Subdivision search by bounds | `search_bounds4` recursively bisects, prunes with exact curve bounds, and returns midpoint estimates for matching boxes | Same implementation | Shared internal algorithm and separate scalar/generic overloads; upstream fixtures pass in both baselines. |
| Point-to-parameter solving | `solve_curve_for_t` accepts roots near the interval and clips roots within 0.001 of endpoints | Adds configurable axis accuracy; filters roots to the open interval, then explicitly adds exactly matching endpoints | Separate versioned policies and tests are implemented. A temporary differential harness compared 10,000 seeded random scalar cases against the `roots-dotnet` 0.0.6 and 0.0.8 analytical APIs: zero root-set mismatches at 1e-6 tolerance, with maximum observed difference about 6.11e-11. This is useful cross-port evidence, but it does not replace comparison against the upstream Rust roots tests or adversarial numerical cases. |

## Source evidence

- 0.3.1: `src/bezier/derivative.rs`, `tangent.rs`, `normal.rs`, `bounds.rs`, `section.rs`, `solve.rs`, and `intersection/curve_line.rs`; corresponding tests `tests/bezier/derivative.rs`, `tangent.rs`, `normal.rs`, `bounds.rs`, `section.rs`, `solve.rs`, and `intersection.rs` at commit `fccd933942532562557be2a61a706ebc0a1f1888`.
- 0.8.0 crate-release source: the same module and test paths at commit `59e235e20cf1d2de919d257a9eead53f49671128`.

## Remaining audit work

Curve-line/ray intersections and the search module have initial fixture coverage. The endpoint-policy difference is implemented. Remaining solver QA includes the actual upstream Rust roots baselines, repeated/near-degenerate roots, and broader point-solving edge cases. The rest of each crate still needs systematic API comparison: coordinate types and traits, line/arc modules, fit algorithms, curve-curve intersections/clipping, nearest-point algorithms, deformation/offset algorithms, paths and path arithmetic, rasterization/vectorization, and debug utilities. Matching names or source files do not establish API or behavioral equivalence; compare signatures, edge cases, and test intent as each area is ported.

## Upstream test-run status

At the exact 0.3.1 commit, a clean temporary source archive ran 330 Rust tests successfully under `wasm32-wasip1`/Node. The static attribute count is 331; the extra attribute is in `tests/bezier/path/arithmetic_intersect.rs`, which is not declared in the integration-test module tree and is not discovered by Cargo. The exact 0.8.0 source commit could not complete Cargo compilation because proc-macro build scripts need the host MSVC linker (`link.exe`), which is unavailable here. No upstream worktree files were changed; the Rust run used source archives in a temporary workspace.