# 0.8.0 Newton intercept numerical edges

Baseline: published `flo_curves` 0.8.0 crate archive, embedded upstream source commit `59e235e20cf1d2de919d257a9eead53f49671128`; archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`.

`BezierNewtonInterceptV080OracleTests.NewtonInterceptMatchesPinnedRustOracleAtNumericalEdges` compares the public `find_x_intercept_newton_raphson` behavior with `newton_intercept_080.rs`, compiled as a disposable Rust executable against that archive. It covers a constant polynomial whose derivative is zero, an exact zero at the initial guess, equality with the `1e-10` residual threshold, the next representable residual above that threshold, a cubic Newton cycle that consumes the 30-iteration limit, and NaN propagation. The reference run returned, respectively, the initial guess, `0`, `0`, `-1.00000000000000017e-10`, `-2.66453525910037570e-15`, and NaN.

The focused regression passes 1/1 on Windows and Linux, and the full .NET 8 Release suites pass 1,702/1,702 on both hosts. These cases pin the source's early-return boundary, iteration cap, and floating-point edge behavior. They do not claim broad conditioning or convergence guarantees for arbitrary polynomials.
