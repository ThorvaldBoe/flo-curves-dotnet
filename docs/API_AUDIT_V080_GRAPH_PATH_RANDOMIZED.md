# flo_curves 0.8.0 randomized irregular GraphPath pair audit

## Baseline and generator

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, from embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive pins `roots` 0.0.8. The deterministic generator uses `rand` 0.9.5 and creates 144 pairs of closed six-cubic irregular loops from three independent `StdRng` seeds: `[160..191]`, `[192..223]`, and `[224..255]`. The original 96 fixture records are unchanged after newline normalization; the third seed adds 48 independent cases. Inputs vary center positions, radii, radial perturbations, Bézier handle lengths, overlap placement, and independent winding direction.

The 144 cases contain 24 disjoint pairs, 24 contained pairs, and 96 partial-overlap pairs. The first 96 case records match after newline normalization in both host fixtures. Each input header serializes all 76 coordinates so the C# test reconstructs each exact Rust input.

## Pinned graph behavior

For every case, the fixture records ordered point slots, directed edges, labels, controls, edge kinds, and successor indices resolved through public `following_edge_ref`. Rust Windows/MSVC and Linux Rust 1.100.1 have identical row structure, topology, labels, and successor mappings. 173 numeric fields differ across hosts, with maximum absolute difference `2.48689957516035e-14`; host-specific fixtures preserve those values. The graph count distribution is 48 cases with 12 points/12 edges, 93 with 14 points/16 edges, and three with 16 points/20 edges.

`GraphPathV080Tests.SeededIrregularSixCubicCollisionMatrixMatchesPinnedRustGraphs` compares all 144 complete graphs. The focused differential passes 1/1 on Windows and Linux. Full .NET 8 Release suites pass 1,726/1,726 on both hosts, with no failures or skips.

Windows fixture SHA-256: `42EB223CD39885DCCDC6350884C7FB5D00B7F4D37E480BA72ED2E7426BC26398`. Linux fixture SHA-256: `198FE20A8A50E2416E97D55B9CFC0C0912174D2F39B741D62096150E7EF2E044`. LF-normalized generator SHA-256: `A357C0E3F272A9CA9BA0BA70E3B2F882FD22DD6553A3FD0D9A0992CF214CC872`.

This triples the fixed-seed irregular pair sample and broadens the tested path arrangements; it does not establish parity for arbitrary random seeds, all collision topologies, or macOS floating-point output.
