# flo_curves 0.8.0 Arc API audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive manifest pins `roots` 0.0.8 (not used by the Arc implementation). `src/arc/mod.rs` declares `circle` private and publicly re-exports `circle::*` from `flo_curves::arc`. The published archive's active Arc assertions are the three unit tests under `#[cfg(test)]` in `src/arc/circle.rs`.

## Public items and C# mapping

| Rust item | Rust signature/contract | C# V0_8_0 counterpart | Disposition |
| --- | --- | --- | --- |
| `Circle<Coord>` | `Coord: Coordinate2D + Coordinate`; public `center: Coord` and `radius: f64`; derives `Clone, Copy` | `FloCurves.V0_8_0.Arc.Circle<TPoint>` with public settable `Center` and `Radius`, mutable struct | Present. C#'s `struct, IVectorCoordinate2D<TPoint>` expresses the point contract. C# properties and ordinary value-type equality/default construction are language shape differences; Rust provides no `Default`, `Debug`, or equality derive here. Direct assignment to both `Center` and `Radius`, including independent value-copy behavior, is tested in `VersionedApiBoundaryTests.CircleAndCircularArcRetainRustCopyValueSemanticsInBothBaselines`. |
| `Circle::new(center, radius)` | Stores both arguments without validation | `Circle(TPoint center, double radius)` | Present. Zero, negative, NaN, and infinite radii are not rejected by the constructor. |
| `Circle::arc(&self, start_radians, end_radians)` | Returns `CircularArc<'_, Coord>` borrowing the circle immutably | `Circle<TPoint>.Arc(startRadians, endRadians)` | Present. `CircularArc<TPoint>` captures center/radius and angles in a readonly value instead of representing a Rust borrow lifetime. |
| `Circle::to_curves<Curve: BezierCurveFactory<Point=Coord>>() -> Vec<Curve>` | Returns four cubic quarter-arcs, starting at π/4 and advancing by π/2 | `ToCurves<TCurve>()`, plus a built-in `ToCurves()` convenience | Present. The generic overload preserves the requested output factory; the no-argument overload selects `Curve<TPoint>`. |
| `Circle::to_path<P: BezierPathFactory<Point=Coord>>() -> P` | Builds four built-in `Curve` arcs and calls `P::from_points(start, segments)` | `ToPath<TPath>()`, plus built-in `ToPath()` | Present. C# matches the source's built-in intermediate curves and selected final path factory. |
| `CircularArc<'a, Coord>` | `Coord: 'a + Coordinate2D + Coordinate`; derives `Clone, Copy`; private circle reference and start/end radians | `CircularArc<TPoint>` readonly struct with private center/radius/angle fields | Present. The borrow lifetime is necessarily absent; there is no public direct constructor. |
| `CircularArc::to_bezier_curve<Curve: BezierCurveFactory<Point=Coord>>() -> Curve` | Converts the sweep to one cubic; source warns sweeps greater than 90° become inaccurate | `ToBezierCurve<TCurve>()`, plus built-in `ToBezierCurve()` | Present. Both overloads use the caller's factory or built-in `Curve<TPoint>`. |

No Rust Arc type derives `Debug`, `PartialEq`, `Eq`, or `Hash`, and the module exports no traits or free functions. The arc conversion uses the half-angle construction, rotates by the start angle, scales by the stored radius, translates by center, and does not normalize/clamp the sweep or validate the radius. As in 0.3.1, zero sweep divides by zero while constructing controls; C# tests pin the resulting non-finite controls. The 0.8.0 tests also pin zero and negative circle radii. The C# sweep matrix samples sweeps through 81°; the source's greater-than-90° accuracy warning is represented in the C# XML documentation, not an active source assertion.

## Active source-test mapping

| Active Rust test in pinned archive source | Assertion intent | C# coverage |
| --- | --- | --- |
| `can_convert_unit_arc` | A unit-circle quarter arc starts/ends within 0.01 of the expected cardinal points | `ArcV0_8_0Tests.QuarterCircleArcHasTheExpectedEndpoints` |
| `circle_is_roughly_circular` | Four unit-radius curves, sampled at tenths, remain within 0.01 radial error | `CircleCurvesStayNearTheRequestedRadius` covers this sample pattern plus translated and radius-two circles. |
| `circle_path_is_roughly_circular` | Four path curves around center `(5,5)`, radius 4, remain within 0.01 radial error | `CirclePathContainsFourCircularSegments` checks the four segments and same radial sample tolerance. |

The three active Rust tests use built-in `Curve`/`SimpleBezierPath` factories; they do not call the public generic output-factory overloads. Before this audit, `ArcV0_8_0Tests` likewise tested only the built-in overloads. The new `ArcConversionsHonorCallerSelectedCurveAndPathFactories` regression verifies all three generic call shapes (`Circle.ToCurves<TCurve>`, `CircularArc.ToBezierCurve<TCurve>`, and `Circle.ToPath<TPath>`) and compares their ordered geometry with the built-in results. The V0_3_1 Arc audit has an analogous factory test, but it does not exercise the independently namespaced V0_8_0 methods.

Additional C# cases exercise zero-sweep non-finite control behavior, zero and negative radii, and multiple arc sweeps. These are extensions beyond the three active Rust tests, not baseline discrepancies.

## Result

The public 0.8.0 Arc symbols map to the C# surface with only the Rust lifetime and field/property adaptations described above. A concrete test gap existed for the three public generic output factories in this namespace; it is now covered. No production mismatch was found.
