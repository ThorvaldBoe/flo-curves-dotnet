# flo_curves 0.8.0 adaptive curve-length error matrix

The exact published `flo_curves` 0.8.0 source returns the curve length selected by its `max_error`-controlled subdivision algorithm. This is version-specific: 0.3.1 exposes `estimate_length(max_t)`, which samples a fixed parameter interval count, while 0.8.0 uses adaptive subdivision. Keep their oracles separate.

The fixture records ten calls from source commit `59e235e20cf1d2de919d257a9eead53f49671128`, built from published crate archive `flo_curves-0.8.0.crate` (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`) with `roots` 0.0.8. It varies the max error over one S curve, reverses that curve, checks a point curve, samples a tiny curve at two error thresholds, and translates/scales the S curve near `(1e9, -2e9)`.

Pinned observations include the straight endpoint chord length at a very coarse error (`17.07106781186547551`), increasing refinement as the error tightens, a zero length for the point curve, and a nonzero tiny-curve result (`0.00000026180339887`) at both requested errors. The latter is consistent with a finite subdivision floor in this source. Reversal retains the same reported result for the tested curve. The C# differential compares all ten outputs with absolute tolerance `1e-8`.

This is a focused behavior slice, not a complete audit of invalid/non-finite error inputs or adaptive subdivision termination limits.
