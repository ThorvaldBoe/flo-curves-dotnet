# flo_curves 0.8.0 randomized irregular GraphPath pair audit

## Baseline and generator

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, from embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive pins `roots` 0.0.8. The deterministic generator uses `rand` 0.9.5 and creates 48 pairs of closed six-cubic irregular loops from a fixed `StdRng` seed. Inputs vary center positions, radii, radial perturbations, Bézier handle lengths, overlap placement, and independent winding direction.

The 48 cases contain 8 disjoint pairs, 8 contained pairs, and 32 partial-overlap pairs. The original 24-case prefix is preserved byte-for-byte in both host fixtures; this adds 24 new independent path pairs. Each input header serializes all 76 coordinates so the C# test reconstructs each exact Rust input.

## Pinned graph behavior

For every case, the fixture records ordered point slots, directed edges, labels, controls, edge kinds, and successor indices resolved through public `following_edge_ref`. Rust Windows/MSVC and Linux Rust 1.100.1 have identical row structure, topology, labels, and successor mappings. Forty numeric fields differ across hosts, with maximum absolute difference `7.105427357601e-15`; host-specific fixtures preserve those values. The graph count distribution is 16 cases with 12 points/12 edges, 31 with 14 points/16 edges, and one with 16 points/20 edges.

`GraphPathV080Tests.SeededIrregularSixCubicCollisionMatrixMatchesPinnedRustGraphs` compares all 48 complete graphs. The focused differential passes 1/1 on Windows and Linux. Full .NET 8 Release suites pass 1,713/1,713 on both hosts, with no failures or skips.

Windows fixture SHA-256: `3F797CBAA938DFB2E908E588D812EF74E46CE2C7630CFF53D8C266B58883278B`. Linux fixture SHA-256: `851E2011156E19E94BFA5D59F9C4F6A466A51CAB07C469F8BEDB21D7C25FF36D`. LF-normalized generator SHA-256: `FD75B3DF0357A63F64EFE70186A70199E422A9D1D33B6F819781B463FED21150`.

This doubles the fixed-seed irregular pair sample and broadens the tested path arrangements; it does not establish parity for arbitrary random seeds, all collision topologies, or macOS floating-point output.
