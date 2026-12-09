# flo_curves 0.3.1 coordinate API audit

## Baseline

This inventory covers the exact 0.3.1 tag source at commit `fccd933942532562557be2a61a706ebc0a1f1888`, primarily `src/geo/coordinate.rs`, with exports declared in `src/geo/mod.rs`. The 0.3.1 baseline has no `coord2.rs`; `Coord2` is defined in `coordinate.rs`. The linked crate tests use `roots` 0.0.6.

## Public Rust items and C# mapping

| Rust item | Rust contract | C# mapping and audit result |
| --- | --- | --- |
| `Coordinate` | `Sized + Copy + Add<Self> + Sub<Self> + Mul<f64> + PartialEq`; required `from_components`, `origin`, `len`, `get`, `from_biggest_components`, and `from_smallest_components`; defaults `distance_to`, `dot`, `magnitude`, `to_unit_vector`, `is_nan`, `round`, `is_near_to`, and `smooth` | `ICoordinate<TSelf>` carries the self-typed arithmetic/equality constraints and required members; default dot, magnitude, and distance are interface members. `CoordinateOperations` supplies the remaining default operations. Component counts and indexes map to `nuint`, with checked or explicit `int` adapters for .NET callers. |
| `Coordinate2D` | Accessors `x`, `y`; default `coords()` | `ICoordinate2D<TSelf>` is independent of vector arithmetic and supplies `Coords()`. This preserves the ability to describe accessor-only 2D values. |
| `Coordinate3D` | Accessors `x`, `y`, `z` | `ICoordinate3D<TSelf>` is the standalone dimensional contract. The Rust baseline exports this trait but no concrete `Coord3` implementation. |
| `Coord2` | Public tuple fields; derives `Copy`, `Clone`, `PartialEq`, `Debug`; implements `Coordinate` and `Coordinate2D`; optimized `dot` and `distance_to` | Shared `FloCurves.Coord2` exposes mutable `X`/`Y` properties and implements `IVectorCoordinate2D<Coord2>`, which combines the corresponding contracts. It retains componentwise `==` equality and the direct source distance/dot formulas. `Item1`/`Item2`, deconstruction, record formatting, and `FromCoordinate` are C# conveniences; `FromCoordinate` and tuple adapters originate in the later 0.8.0 surface, so they are not 0.3.1 named API. |
| `f64: Coordinate` | Primitive `f64` implements all scalar coordinate operations | C# cannot make `double` implement `ICoordinate<double>`. The internal `ScalarCoordinate1` serves scalar projections; the public scalar wrapper is `Supplemental.V0_3_1.Geometry.Coord1`, outside the versioned 0.3.1 API. This is an explicit representation adaptation: C# generic APIs use the wrapper rather than `Curve<double>`. |

## Behavior and tests

The C# default operations preserve the source formulas: distance subtracts then dots, zero magnitude maps to the origin in `ToUnitVector`, near checks compare squared distance with squared threshold, rounding uses midpoint-away-from-zero, and smoothing repeats the nearest endpoint when its weight window extends beyond the input. `Coord2` componentwise equality uses IEEE `==`, so NaN components compare unequal as in Rust `PartialEq`.

Existing coverage is spread across `CoordinateTests`, `CoordinateDimensionsV031Tests`, `Coord3V031Tests`, and `CoordinateDimensionTraitTests`. It checks basic dot/distance/unit-vector/round behavior; generic one-dimensional curve/bounds operations through the supplemental `Coord1`; generic 3D curve operations through supplemental `Coord3`; and accessor-only 2D/3D interface separation. A focused regression also pins negative midpoint rounding, negative rounding accuracy, negative near-distance thresholds, NaN versus infinity, smoothing endpoint extension, and empty smoothing weights against the corresponding source formulas. The scalar and 3D helper types remain supplemental because the baseline has no corresponding concrete types.

No missing named coordinate trait operation was confirmed in this bounded audit. The edge regression now includes a pinned Rust-output differential for NaN and infinity placement, signed-zero/tie and exceptional-accuracy rounding, near checks at threshold and non-finite boundaries, smoothing windows of lengths 0/1/2/4/7 with NaN weights, and invalid component indexes. Windows/MSVC and offline Linux Rust 1.100.1 produce byte-identical output, and the focused C# comparison passes on both hosts. The generic formula is still not exhaustively sampled across arbitrary custom coordinate types. The `double` to `Coord1` substitution and C# convenience members should remain visible in API documentation rather than be presented as identical signatures.
