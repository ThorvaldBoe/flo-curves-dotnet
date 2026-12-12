# flo_curves 0.3.1 Arc API audit

## Baseline and exports

The baseline is the exact upstream 0.3.1 source commit `fccd933942532562557be2a61a706ebc0a1f1888`. In `src/lib.rs`, `arc` is a public module; `src/arc/mod.rs` privately declares `circle` and re-exports `circle::*`. The module exports two public types and no traits or free functions. The tag manifest pins `roots` 0.0.6, though the Arc implementation does not call it.

| Rust public item | Rust contract | C# V0_3_1 counterpart | Disposition |
| --- | --- | --- | --- |
| `Circle<Coord>` | `Coord: Coordinate2D + Coordinate`; public mutable `center: Coord` and `radius: f64`; derives `Clone, Copy` only | `FloCurves.V0_3_1.Arc.Circle<TPoint>`; settable `Center` and `Radius`; mutable struct | Present. C# uses a struct and vector-coordinate constraint to model the source value and 2D coordinate requirements. Its generated .NET equality/hash and `default` construction are language behavior, not Rust derives. Direct assignment to both `Center` and `Radius`, including independent value-copy behavior, is tested in `VersionedApiBoundaryTests.CircleAndCircularArcRetainRustCopyValueSemanticsInBothBaselines`. |
| `Circle::new(center, radius)` | Constructs the two stored values without validation | `Circle(TPoint center, double radius)` | Present. Zero, negative, NaN, or infinite radii are not rejected by the Rust constructor; the source tests do not assert those cases. |
| `Circle::arc(&self, start_radians, end_radians) -> CircularArc<'_, Coord>` | Returns an arc borrowing the circle immutably for its lifetime | `Circle<TPoint>.Arc(...) -> CircularArc<TPoint>` | Present with a necessary lifetime adaptation: C# `CircularArc` is a readonly value that captures center/radius and angles instead of retaining a borrow. |
| `Circle::to_curves<Curve: BezierCurveFactory<Point=Coord>>() -> Vec<Curve>` | Produces four cubic quarter-arcs; starts at π/4 and proceeds in π/2 increments | `ToCurves<TCurve>()`, plus a no-type-argument overload returning `Curve<TPoint>[]` | Present. The generic overload preserves the selected output curve factory; the built-in overload is a C# convenience. |
| `Circle::to_path<P: BezierPathFactory<Point=Coord>>() -> P` | Builds four arc curves, then calls the selected path factory with their start and segments | `ToPath<TPath>()`, plus a built-in `BezierPath<TPoint>` overload | Present. Rust itself constructs intermediate `Curve<_>` values before calling `P::from_points`. |
| `CircularArc<'a, Coord>` | `Coord: 'a + Coordinate2D + Coordinate`; derives `Clone, Copy` only; stores a private `&'a Circle<Coord>` and private start/end radians | `CircularArc<TPoint>` readonly struct with private center, radius, and angle fields | Present. The C# type cannot express the Rust borrow lifetime and is constructible through `Circle.Arc`; C# also permits `default(CircularArc<TPoint>)`. |
| `CircularArc::to_bezier_curve<Curve: BezierCurveFactory<Point=Coord>>() -> Curve` | Converts the stored sweep to one cubic curve; source warns that sweeps above 90° are inaccurate | `ToBezierCurve<TCurve>()`, plus a built-in `Curve<TPoint>` overload | Present. The generic overload uses the caller's curve factory. |

Neither Rust Arc type derives `Debug`, `PartialEq`, `Eq`, or `Hash`; the C# structs do not add named debug or clone APIs. Ordinary C# struct equality/hash behavior remains a language adaptation. The source conversion evaluates a normalized arc control polygon, rotates by the start angle, scales by radius, translates by center, and creates the selected curve. It neither clamps the sweep nor validates the radius. Both source and C# preserve the resulting non-finite control values for an exactly zero sweep; the existing C# test pins that source-arithmetic behavior.

## Active upstream test mapping

There is no `tests/arc` or `tests/bezier/arc.rs` integration-test file at the pinned commit. The active upstream Arc assertions are the three `#[test]` functions nested under `#[cfg(test)]` in `src/arc/circle.rs`:

| Active Rust test | Assertion intent | C# test coverage |
| --- | --- | --- |
| `can_convert_unit_arc` | Convert a unit-circle quarter arc; start and end are within `0.01` of `(0,1)` and `(1,0)` | `ArcV0_3_1Tests.QuarterCircleArcHasTheExpectedEndpoints` |
| `circle_is_roughly_circular` | For each of four radius-one curves, sample `t=0..1` in tenths and keep radial error below `0.01` | `ArcV0_3_1Tests.CircleCurvesStayNearTheRequestedRadius` includes this sample grid plus translated and radius-two circles |
| `circle_path_is_roughly_circular` | For four radius-four path curves centered at `(5,5)`, sample tenths and keep radial error below `0.01` | `ArcV0_3_1Tests.CirclePathContainsFourCircularSegments` checks four segments and the same radial tolerance |

The C# suite also adds `CircularArcSweepMatrixStaysNearTheRequestedRadius` and `ZeroSweepArcPreservesThePinnedNonFiniteControlBehavior`; these extend beyond the three active Rust unit tests. The active Rust tests use only the built-in `Curve` and `SimpleBezierPath`, so they do not exercise the public output-factory generic call shapes. `ArcV0_3_1Tests.ArcConversionsHonorCallerSelectedCurveAndPathFactories` now verifies all three generic factory routes: `Circle.ToCurves<TCurve>`, `CircularArc.ToBezierCurve<TCurve>`, and `Circle.ToPath<TPath>`. It checks that the caller-selected types are returned and preserve the built-in geometry. This closes a test gap without changing production behavior.

## Result

Every public Arc symbol and active source assertion maps to the C# surface. No missing API or confirmed numerical behavior mismatch was found. The focused factory-dispatch regression covers the only notable public-call-shape gap found in existing C# tests.
