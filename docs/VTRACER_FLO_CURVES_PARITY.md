# VTracer-dependent `flo_curves` parity

This checklist follows the dependency map from VTracer 1.0.0 through both `flo_curves` versions. The versions remain separate because VTracer directly uses 0.8.0, while VisionCortex 0.9.3 brings in 0.3.1.

## Mapped call surface

| Dependency path | Rust item used | C# surface and evidence | Status |
| --- | --- | --- | --- |
| VTracer → `flo_curves` 0.8.0 | `bezier::fit_curve_cubic` with explicit tangents | `CurveFittingCubicV080OracleTests` compares all ordered curve fields against 17 exact-archive cases. The matrix includes endpoint tangent direction/scale variants and zero, small positive, ordinary positive, positive infinity, and NaN tolerances. | Covered; exact Windows Rust differential passes. |
| VTracer → `flo_curves` 0.8.0 | `Coord2` inputs and tangent values | The same differential exercises the two-dimensional coordinate arithmetic used by the fitter; coordinate edge oracle tests separately pin coordinate operations. | Covered by mapped fitter and coordinate tests. |
| VTracer → `flo_curves` 0.8.0 | `Curve<Coord2>` output fields: start, two controls, end | Every generated curve compares all eight ordered scalar fields against the 0.8.0 release archive. | Covered. |
| VTracer → VisionCortex 0.9.3 → `flo_curves` 0.3.1 | `BezierCurveFactory::fit_from_points`, whose default delegates to `fit_curve` | `CurveFittingV031Tests.FactoryFitFromPointsMatchesTheMappedVisionCortexCall` directly exercises the C# static factory convenience. `CurveFittingRustOracleTests.V031CurveFittingMatchesPinnedWindowsRustOutputs`, tolerance-edge, random, reversed, and adversarial fitting oracles compare output against the exact 0.3.1 tag. | Covered; mapped call and baseline fitter agree. |
| Same 0.3.1 path | `Coordinate` and `Coordinate2D` requirements implemented by VisionCortex `Point2<f64>` | C# `ICoordinate`/`ICoordinate2D` contracts are exercised by coordinate oracle tests; fitting output is differentially checked using `Coord2`, the port's two-dimensional value type. | Covered at the C# coordinate/fitter boundary. |

## Gate result

**The VTracer-dependent method-parity gate is complete for the mapped call surface; no mismatch is currently known.** The focused differential tests passed, the explicit factory-dispatch check passed, and the full .NET 8 Release suite passed 1,969/1,969 on both Windows and Linux.

The direct-cubic oracle now covers 17 cases per baseline: 83 curves for 0.3.1 and 89 for 0.8.0. The 0.3.1 fixture was generated from exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888` with roots 0.0.6. The 0.8.0 fixture was generated from the published crate archive with SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` (source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8). The upstream checkouts were not changed.

This is a strong, finite behavioral differential, not a proof for every possible floating-point input. Both Rust 1.100.1 Windows/MSVC and Linux regenerations are byte-identical for all 17 direct-cubic cases in each version. The complete C# suite also passes on both hosts. This checklist is specifically for the `flo_curves` methods and value contracts reached by VTracer. VisionCortex's point sampling, endpoint welding, and path wrappers and VTracer's run sampling/acceptance logic remain consumer-library behavior outside this method-level gate.

## Next phase

With the mapped surface covered, continue the broader `flo_curves` parity audit using the open issue register and version-specific API inventories. Keep the 0.3.1 and 0.8.0 behaviors distinct unless a direct API and behavior comparison supports sharing an implementation.
