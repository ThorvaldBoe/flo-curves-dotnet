# flo_curves 0.8.0 Bézier Basis Helpers Source-Test Map

## Baseline and exports

This map uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`. `src/bezier/mod.rs` keeps `basis` private and glob-re-exports its public functions through `bezier`.

The module exports `bezier_coefficients<Point: Coordinate>(dimension: usize, &Point, &Point, &Point, &Point) -> (f64,f64,f64,f64)`, `basis<Point: Coordinate>(t, w1, w2, w3, w4) -> Point`, `de_casteljau_n<Point: Coordinate, const N: usize>(t, SmallVec<[Point;N]>) -> Point`, and the degree-specific `de_casteljau2`, `de_casteljau3`, and `de_casteljau4` helpers. The C# mappings are `BezierAlgorithms.BezierCoefficients`, `Basis`, and `DeCasteljauN` / `DeCasteljau2` / `DeCasteljau3` / `DeCasteljau4`. Generic overloads use `TPoint : struct, ICoordinate<TPoint>`; scalar `double` overloads adapt the Rust `Coordinate for f64` use case. C#'s `IReadOnlyList<TPoint>` replaces the const-sized `SmallVec` input for `DeCasteljauN`.

## Active source assertions and C# tests

At the pinned source commit, `tests/bezier/basis.rs` (Git blob SHA `a6fc4dadf53776be99f36a20e473b350c20eed41`) has three active tests:

| Rust test | Assertion | C# mapping |
| --- | --- | --- |
| `basis_at_t0_is_w1`, `basis_at_t1_is_w4` | Scalar `basis` returns the first/fourth scalar control at parameters 0 and 1. | The added `BasisHelpersV080Tests.ScalarBasisAndDeCasteljau4MatchPinnedEndpointAndSamplingAssertions` ports both scalar endpoint checks. `BezierV080Tests.BasisHasExpectedEndpointsAndAgreesWithDeCasteljau` also checks generic `Coord2` endpoints. |
| `basis_agrees_with_de_casteljau` | For controls `(2,3,4,5)`, samples `t=0..0.99` and compares scalar `basis` with scalar cubic `de_casteljau4` using the source helper's absolute error below `1e-4`. | The added scalar test runs the same 100 parameters and compares the direct scalar overloads at `1e-12`. The existing generic `BezierV080Tests.BasisHasExpectedEndpointsAndAgreesWithDeCasteljau` checks the point overloads. |

The remaining module exports are covered in their neighboring tests: `BezierV080Tests.BezierCoefficientsExposeTheCubicPowerBasis` checks both coordinate dimensions; `ArbitraryDegreeBezierV080Tests.ArbitraryDegreeEvaluationAgreesAcrossSubdivision` exercises `DeCasteljauN`; and `CurveCharacteristicsV080Tests` directly invokes generic `DeCasteljau2` and `DeCasteljau3`. Before this addition, the scalar `DeCasteljau2`/`DeCasteljau3` overloads were not directly tested; the new `ScalarDeCasteljau2And3MatchTheGenericCoordinateOverloads` closes that API-overload coverage gap.

No source-to-C# behavioral mismatch was found. The additions cover direct scalar calls; generic coordinate and coefficient behavior already had focused coverage. This audit does not expand into derivative or subdivision algorithms, which have separate tests and records.
