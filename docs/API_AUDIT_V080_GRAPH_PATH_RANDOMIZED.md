# flo_curves 0.8.0 randomized irregular GraphPath pair audit

## Baseline and generator

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, from embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive pins `roots` 0.0.8. The deterministic generator uses `rand` 0.9.5 and creates 96 pairs of closed six-cubic irregular loops from two independent `StdRng` seeds: `[160..191]` and `[192..223]`. Inputs vary center positions, radii, radial perturbations, Bézier handle lengths, overlap placement, and independent winding direction.

The 96 cases contain 16 disjoint pairs, 16 contained pairs, and 64 partial-overlap pairs. The original first 48 cases are preserved byte-for-byte in both host fixtures; the second seed adds 48 independent path pairs. Each input header serializes all 76 coordinates so the C# test reconstructs each exact Rust input.

## Pinned graph behavior

For every case, the fixture records ordered point slots, directed edges, labels, controls, edge kinds, and successor indices resolved through public `following_edge_ref`. Rust Windows/MSVC and Linux Rust 1.100.1 have identical row structure, topology, labels, and successor mappings. 135 numeric fields differ across hosts, with maximum absolute difference `1.4210854715202e-14`; host-specific fixtures preserve those values. The graph count distribution is 32 cases with 12 points/12 edges, 62 with 14 points/16 edges, and two with 16 points/20 edges.

`GraphPathV080Tests.SeededIrregularSixCubicCollisionMatrixMatchesPinnedRustGraphs` compares all 48 complete graphs. The focused differential passes 1/1 on Windows and Linux. Full .NET 8 Release suites pass 1,713/1,713 on both hosts, with no failures or skips.

Windows fixture SHA-256: `745DF1D3D19F9E764AF520B298652A70C0CBE51D0298DD903E8D5E491C98DB44`. Linux fixture SHA-256: `2777049529933248CFEB0AE342E609D46E4438EBBD71FD4B979AF323D04A510E`. LF-normalized generator SHA-256: `50A84DCA4ABE3F90641AD31AAC1637FA59AEFAB3664890AC042BB8741FF265FD`.

This doubles the fixed-seed irregular pair sample and broadens the tested path arrangements; it does not establish parity for arbitrary random seeds, all collision topologies, or macOS floating-point output.
