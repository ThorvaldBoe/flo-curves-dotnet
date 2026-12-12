# flo_curves 0.3.1 GraphPath affine scale and translation audit

## Baseline and inputs

The Rust oracle is built from exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888` (`0.3.1`), whose manifest pins `roots` 0.0.6. The generator reuses the opposed cubic pair from the curved-collision transition matrix: one arch from `(0,0)` to `(10,0)` and a second arch eight units above it, with collision accuracy `0.01`.

Five additional cases apply uniform scales of `0.1`, `10`, and `1000` (scaling the accuracy proportionally), and translations to `(1e6,-1e6)` and `(1e8,-1e8)`. Each fixture records point-slot order, coordinates, directed edge order, endpoints, labels, controls, and following-edge slots.

## Results and C# comparison

Every Rust case returns six point slots and eight directed edges. Windows/MSVC and offline Linux Rust 1.100.1 outputs preserve the same row structure and graph topology. Their maximum numeric difference is `1.49011611938477e-8`, in the `1e8` translation case; other cases differ by at most `1.11022302462516e-16`.

`GraphPathV031Tests.CurvedCollisionTransitionMatrixMatchesPinnedRust031` compares all 17 transition and affine cases on each host. The five new cases pass on Windows and Linux. The translated `1e8` case allows absolute tolerance `1e-7`, which covers the measured host difference at that coordinate magnitude; the remaining cases retain `1e-8`.

The Rust generator and all host fixtures are listed in `tests/FloCurves.Tests/Fixtures/graphpath-curved-matrix-0.3.1.sha256`. The exact upstream checkout was not modified.

This extends scale and translation coverage for one crossing geometry. It does not establish parity for arbitrary path pairs, scales, translations, or macOS floating-point output.
