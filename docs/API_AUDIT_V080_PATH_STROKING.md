# flo_curves 0.8.0 Path Stroking API Audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive uses `roots` 0.0.8. `bezier/path/mod.rs` declares `stroke` private and re-exports it with `pub use self::stroke::*`, making the public items available from the path module.

The complete public stroke surface in `src/bezier/path/stroke.rs` is `LineJoin`, `LineCap`, `StrokeOptions`, and `stroke_path`. The join helper, cap rendering, offset helpers, and internal geometry functions are private. No public option fields or getters are exported.

## Rust items and behavior

`LineJoin` has `Miter`, `Round`, and `Bevel` variants. `LineCap` has `Butt`, `Round`, and `Square`. Both derive `Clone`, `Copy`, `PartialEq`, `Eq`, `PartialOrd`, `Ord`, `Hash`, and `Debug`.

`StrokeOptions` has private fields `accuracy: f64`, `min_sample_distance: f64`, `join: LineJoin`, `start_cap: LineCap`, `end_cap: LineCap`, and `remove_interior_points: bool`. It derives `Clone`, `Copy`, `PartialEq`, `PartialOrd`, and `Debug`; it does not implement `Eq` or `Hash`. `Default` sets accuracy and minimum sample distance to `0.1`, bevel join, butt start/end caps, and cleanup off. Its public builder methods consume and return `Self`: `with_accuracy(f64)`, `with_min_sample_distance(f64)`, `with_join(LineJoin)`, `with_start_cap(LineCap)`, `with_end_cap(LineCap)`, and `with_remove_interior_points()` (which sets the flag to true). Rust's derived partial comparison follows field declaration order and becomes unordered when a compared float is NaN.

The only public operation is:

```rust
pub fn stroke_path<TPathFactory, TCoord>(
    path: &impl BezierPath<Point = TCoord>,
    width: f64,
    options: &StrokeOptions,
) -> Vec<TPathFactory>
where
    TPathFactory: BezierPathFactory<Point = TCoord>,
    TCoord: Coordinate + Coordinate2D,
```

It offsets the path's curves forward and in reverse at half-width, joins adjacent offset sections using the selected join rule, and closes the outline with a straight segment. Subdivision uses `min_sample_distance`, `accuracy`, and a maximum distance of `width * 20`. With cleanup disabled the generated outline is returned as one path; with `remove_interior_points`, it is passed to `path_remove_interior_points` and may produce multiple paths. If no curve/offset points are generated, the result is empty.

The cap options are presently stored but unused. The source marks non-butt cap support as a TODO and always closes the stroke with a straight line, so `start_cap` and `end_cap` do not affect output in this release. This is pinned source behavior, not a C# divergence.

## C# mapping

The matching implementation is `FloCurves.V0_8_0.Bezier.Path.PathStroking`, with public `LineJoin`, `LineCap`, and `StrokeOptions` types. `StrokePath<TPoint>(IBezierPath<TPoint>, double, StrokeOptions?)` returns built-in `BezierPath<TPoint>` results. `StrokePath<TPath,TPoint>` in `PathStrokingFactories` adapts those paths through `TPath.FromPath`; it constrains `TPath : IBezierPathFactory<TPath,TPoint>` and `TPoint : struct, IVectorCoordinate2D<TPoint>`. The Rust operation has one output-factory generic entry point; the built-in overload and nullable optional options are C# conveniences. The C# point constraint combines the coordinate and 2D requirements at the type boundary.

The C# `StrokeOptions` fields are private and the public API uses corresponding `WithAccuracy`, `WithMinSampleDistance`, `WithJoin`, `WithStartCap`, `WithEndCap`, and `WithRemoveInteriorPoints` value-returning builders. `new StrokeOptions()` and `default(StrokeOptions)` both resolve to the Rust defaults, including through the internal initialized-state fallback. Its read-only record struct supplies value equality and hashing; `PartialCompareTo` reproduces Rust's field order and unordered-NaN result. C# record formatting/operators are language conveniences, and its value type provides copy behavior without a named `Clone` method. The enums preserve the Rust variant names and ordinal values, with normal C# enum value behavior.

The algorithm uses the join option and cleanup flag. The cap properties are intentionally not consulted by stroke generation, matching the pinned Rust TODO. The internal C# join delegate and geometry helpers do not add public Rust API equivalents.

## Existing coverage and result

`PathStrokingV080Tests` covers default/zero-value options, partial ordering and NaN, all join styles, cap no-op behavior, closed paths, pinned Rust stroke outputs for curved, circular, multi-cubic, self-crossing, and hairpin paths, and optional interior cleanup. The separate `PathStrokingCurvedCleanupV080Tests` now adds a closed cubic figure-eight with two lobes meeting at one center point; with width 2 and cleanup enabled, each join style produces three output paths. Its fixture compares every ordered output cubic and verifies each returned loop closes. `PathStrokingFactoryV080Tests.StrokePathReturnsCallerSelectedFactory` covers the caller-selected output type. `VersionedApiBoundaryTests.FillAndStrokeOptionsRetainRustCopyValueSemanticsIn080Baseline` checks that option fields stay non-public and that default value semantics and NaN equality match the source.

The active source assertions map to the C# checks as follows:

| Rust source test | Assertion intent | C# coverage |
| --- | --- | --- |
| `tests/bezier/path/stroke_tests.rs::stroke_closes_path_1` | Stroke the pinned closed self-touching input; require one result, at least one curve, and identical start/end points. | `PathStrokingV080Tests.PinnedClosedInputStrokeRegressionReturnsOneClosedSubpath` uses the same 14-cubic input, width `0.0026041667442768812`, accuracy `0.002`, minimum sample distance `0.001`, bevel join, and butt caps. It preserves the one-path/nonempty/closed assertions and compares all 57 ordered output segments with the host-specific Rust fixture. |
| `src/bezier/path/stroke.rs::test::bevel_join_90_degrees` | The final bevel join segment begins at `(2,2)` and ends at `(3,3)`, each within `0.01`. | `PathStrokeJoinCornersV080Tests.BevelJoinAtNinetyDegreesKeepsThePinnedEndpoints` exercises the same inputs and tolerance. |
| `src/bezier/path/stroke.rs::test::rounded_join_90_degrees` | The final round-join segment begins at `(2,2)` and ends at `(3,2.5)`, each within `0.01`. | `PathStrokeJoinCornersV080Tests.RoundJoinAtNinetyDegreesKeepsThePinnedEndpoints`. |
| `src/bezier/path/stroke.rs::test::rounded_join_180_degrees` | The final round-join segment begins at `(2,2)` and ends at `(2,3)`, each within `0.01`. | `PathStrokeJoinCornersV080Tests.RoundJoinAtOneHundredEightyDegreesKeepsThePinnedEndpoints`. |

The three module tests use `debug_assert!`; Rust's test profile enables those assertions. The C# join tests preserve the exact test inputs and endpoint tolerance. The external closed-path test is covered more strictly by the full ordered-geometry fixture. Fixture generation and archive provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md` under `path_stroke_closed_oracle_080.rs`. This source-test mapping found no uncovered active assertion or public stroke item requiring a new regression.

The `PathStrokingEdgeOracleV080Tests` pins full ordered output for an empty path at widths 2, 0, and -2; a curved arch with accuracy 0.01, its next representable `f64`, and positive infinity; positive-infinite width; and minimum sample distances 0 and positive infinity. It also records a small-scale arch at tight accuracy for minimum distances 0.1 and 0. Rust returns 14 segments at 0.1 and 17 at 0. The small-arch/zero-minimum case is covered by `PathStrokingEdgeOracleV080Tests.SmallCurvedPathWithZeroMinimumSampleDistanceMatchesPinnedRust`; the fixture-backed test compares every ordered segment coordinate. The positive-infinite-width arch returns one four-segment path with signed-infinite endpoints and NaN controls; C# matches the full ordered fixture. The edge-oracle class passes on Windows and Linux. The other finite cases compare all returned segment controls and endpoints in order within `1e-6`.

Zero and negative widths on nonempty paths remain unresolved at the output level. Bounded Windows/MSVC Rust 1.100.1 probes of the 10-unit arch at widths 0 and -2, a straight line at both widths, and a constant cubic at zero width exceeded five seconds without producing output. A network-disabled Linux Rust 1.100.1 run of the 10-unit arch at zero width also hit an explicit five-second timeout (exit 124) without output. The .NET 8 C# implementation likewise exceeded five seconds on the same arch at both widths. The timeout alone does not prove nontermination. Source inspection does establish the negative-width loop for finite nondegenerate inputs: `stroke_path` sets maximum sample distance to `width * 20`, and `offset_lms_subdivisions` keeps inserting midpoint samples whenever the sample distance exceeds that maximum. With a negative maximum, every finite nonnegative distance exceeds it, including zero after parameter midpoint precision is exhausted; the subdivision loop has no stagnation check. Zero width instead sets the maximum to zero and can force impractically deep refinement whenever adjacent offset samples differ. The pinned arch and line have a local adjacent-float stagnation witness: at the last two parameters the midpoint rounds to the endpoint while sample distance remains positive. The current C# curve evaluator reproduces the same adjacent-parameter coordinates and distances in a temporary .NET 8 harness. The full call may exhaust resources before reaching that pair, so this does not prove terminal process behavior. See FLO-001 and its generator note. Keep these cases out of the normal test suite because the Rust baseline itself does not produce bounded results for the tested finite paths. Empty paths with zero and negative widths are safe because the early no-curves path returns before invoking offset subdivision.

No missing public symbol was found. C# adds built-in-path and caller-selected factory overloads and exposes value-type/record conveniences; the option names, defaults, join choices, cap no-op behavior, cleanup result behavior, and generic constraints map to the published 0.8.0 API. No minimum-sample-distance termination mismatch is confirmed: the small-arch zero-minimum case returns Rust-matching output in both a standalone Release harness and the fixture-backed regression above. The positive-infinite-width arch behavior also matches its pinned Rust output. Zero width remains unverified on nonempty paths; the exact repro, evidence, and phase-2 entry criteria are recorded in [FLO-001](PARITY_ISSUES/FLO-001-v080-stroke-zero-width.md). Negative width is source-confirmed to keep subdividing for finite nondegenerate inputs and its tested calls time out, so no output-level comparison is possible.
