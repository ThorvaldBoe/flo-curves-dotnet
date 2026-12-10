# flo_curves 0.8.0 randomized irregular GraphPath pair audit

## Baseline and generator

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, from embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive pins `roots` 0.0.8. The deterministic generator uses `rand` 0.9.5 and creates 192 pairs of closed six-cubic irregular loops from four independent `StdRng` seeds: `[160..191]`, `[192..223]`, `[224..255]`, and `[0..31]`. The original 144 fixture records are unchanged after newline normalization; the fourth seed adds 48 independent cases. Inputs vary center positions, radii, radial perturbations, Bézier handle lengths, overlap placement, and independent winding direction.

The 192 cases contain 32 disjoint pairs, 32 contained pairs, and 128 partial-overlap pairs. The first 144 case records match after newline normalization in both host fixtures. Each input header serializes all 76 coordinates so the C# test reconstructs each exact Rust input.

## Pinned graph behavior

For every case, the fixture records ordered point slots, directed edges, labels, controls, edge kinds, and successor indices resolved through public `following_edge_ref`. Rust Windows/MSVC and Linux Rust 1.100.1 have identical row structure, topology, labels, and successor mappings. 234 numeric fields differ across hosts, with maximum absolute difference `4.3021142204224816e-14`; host-specific fixtures preserve those values. The graph count distribution is 64 cases with 12 points/12 edges, 123 with 14 points/16 edges, one with 15 points/17 edges, and four with 16 points/20 edges. The new seed contributes a previously unseen 15-point/17-edge graph.

`GraphPathV080Tests.SeededIrregularSixCubicCollisionMatrixMatchesPinnedRustGraphs` compares all 192 complete graphs. The focused differential passes 1/1 on Windows and Linux. Full .NET 8 Release suites pass 1,742/1,742 on both hosts with no skips on checkpoint `ad8e3522ca3217111f4c694a1a95165347d503ab`. The original 144 cases remain an exact prefix of each expanded host fixture.

Windows fixture SHA-256: `5EDE71D9D230F0464F5102975AD0961944F12B3F0E7844B784EB2BA1816DEB6B`. Linux fixture SHA-256: `E1A1EE3D5C9B16EF3589CBA1D05EE978D6794AE4865EACE35EE121B459A1B9D1`. LF-normalized generator SHA-256: `8317ACD7E173450BE466907A19665D6FDB0F8466681FA0F644F345B43F6715F8`.

This expands the prior 144-case fixed-seed irregular pair sample by 48 cases and adds an independent seed and graph topology; it does not establish parity for arbitrary random seeds, all collision topologies, or macOS floating-point output.
