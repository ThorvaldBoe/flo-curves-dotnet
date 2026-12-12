# flo_curves 0.8.0 Bézier Subdivision Source-Test Map

## Baseline

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, whose embedded VCS source commit is `59e235e20cf1d2de919d257a9eead53f49671128`. The archive's `src/bezier/mod.rs` privately declares `subdivide` and glob re-exports its public item, `subdivide4`.

The Rust function is generic over `T: Coordinate` and accepts `(t, w1, w2, w3, w4)`, returning `((left start, control1, control2, end), (right start, control1, control2, end))`. It applies De Casteljau interpolation at `t`; each returned segment is parameterized over the corresponding interval of the original cubic. The C# mapping is `BezierAlgorithms.Subdivide4`, with a scalar `double` overload and a generic `TPoint : struct, ICoordinate<TPoint>` overload. `Curve<TPoint>.Subdivide` is an additional object-oriented call surface over the same cubic split. The C# generic constraint models Rust's coordinate arithmetic with a value type and the static coordinate interface.

## Active source assertions and C# coverage

At the pinned source commit, `tests/bezier/subdivide.rs` (Git blob SHA `50940f5a05af0b77c3bfa52107a92438a6995d6c`) contains two active tests:

| Rust test | Assertion | C# mapping |
| --- | --- | --- |
| `subdivide_1` | Splits scalar controls `(1,2,3,4)` at `0.33`; for 100 values `t = 0..0.99`, compares the original cubic at `t * 0.33` with the left cubic at `t`. | `SubdivideV080Tests.DirectScalarSubdivide4MatchesPinnedLeftAndRightParameterRanges` ports this left-interval assertion and `subdivide_2`'s right-interval assertion through the direct scalar `Subdivide4` overload. |
| `subdivide_2` | Compares the original cubic at `0.33 + t * (1 - 0.33)` with the right cubic at `t`, for the same 100 samples. | Same direct scalar test, with a tighter `1e-12` absolute tolerance than the source test's shared approximation helper. |

Before this addition, `BezierV080Tests.CurveEvaluationAndSubdivisionsMatchTheOriginalParameterRanges` covered both ranges through `Curve.Subdivide`, while `ArbitraryDegreeBezierV080Tests.ArbitraryDegreeEvaluationAgreesAcrossSubdivision` covered the distinct arbitrary-degree `SubdivideN` operation. Neither called the public scalar `Subdivide4` overload directly, and the generic point overload had no focused direct-call test. The new generic test verifies its complete left/right control tuples against the scalar result for the corresponding `Coord2` inputs.

No production discrepancy was found. The exact source test assertions are now covered at the direct API boundary as well as through `Curve.Subdivide`; endpoint split behavior is not asserted by the pinned `subdivide.rs` tests and remains outside this source-test map.
