# flo_curves 0.8.0 coordinate extension API audit

## Baseline and source

This review uses the published `flo_curves` 0.8.0 crate archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The extension traits are defined in `src/geo/coordinate_ext.rs` and re-exported from `src/geo/mod.rs`.

## Public API mapping

| Rust 0.8.0 member | C# mapping | Notes |
| --- | --- | --- |
| `CoordinateExt::unit_vector() -> Self` | `CoordinateOperations.UnitVector<TCoordinate>()` | Blanket implementation for every `Coordinate`; produces the positive first-axis basis vector. |
| `Coordinate2DExt::unit_vector_at_angle(radians: impl Into<f64>) -> Self` | `CoordinateOperations.UnitVectorAtAngle<TCoordinate>(double radians)` | Blanket implementation for coordinates implementing both `Coordinate` and `Coordinate2D`; returns `(cos(radians), sin(radians))`. |

Both traits are exported by `geo::*`, and therefore by the crate root. The C# equivalents are public static generic methods rather than extension-trait methods. The rest of the vector operations (`dot`, magnitude, normalization, distance, rounding, near comparison, and smoothing) are part of `Coordinate` itself; they are outside this extension-trait audit.

## Version boundary

The exact 0.3.1 tag `fccd933942532562557be2a61a706ebc0a1f1888` has no `coordinate_ext.rs`, `CoordinateExt`, or `Coordinate2DExt`. The shared, unversioned `CoordinateOperations.UnitVector` and `UnitVectorAtAngle` methods can nevertheless be called with coordinate types from either C# baseline. `CoordinateDimensionsV080Tests.CoordinateUnitVectorExtensionsMatchRustDefinitions` checks the 0.8.0 mapping. This shared C# surface is broader than the 0.3.1 source API; callers needing strict 0.3.1 API fidelity should not treat these methods as 0.3.1 baseline members. The broader shared helper is recorded here rather than represented as a missing 0.3.1 port.

## Scope

This audit confirms the two 0.8.0 extension-trait operations have C# mappings and records their cross-version surface difference. It does not audit every coordinate implementation or establish complete coordinate behavior parity.

## Source-test coverage disposition

The source-commit integration test `tests/coordinates.rs::unit_vector_0_degrees` directly calls `Coord2::unit_vector_at_angle(0.0)`. The C# test currently calls `CoordinateOperations.UnitVectorAtAngle<Coord2>(Math.PI / 2)` and separately checks `CoordinateOperations.UnitVector<Coord2>()`; it does not directly call `UnitVectorAtAngle(0)`. The source's `unit_vector_90_degrees` assertion is covered. Track the missing zero-angle input assertion under [FLO-012](PARITY_ISSUES/FLO-012-crate-wide-api-test-reconciliation.md) as a bounded coverage gap, not a confirmed behavior mismatch.
