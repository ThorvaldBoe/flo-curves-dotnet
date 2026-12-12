# flo_curves 0.8.0 randomized irregular GraphPath pair audit

## Baseline and generator

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, from embedded source commit `59e235e20cf1d2de919d257aeead53f49671128`; the archive pins `roots` 0.0.8. The deterministic generator uses `rand` 0.9.5 and creates 240 pairs of closed six-cubic irregular loops from five independent `StdRng` seeds: `[160..191]`, `[192..223]`, `[224..255]`, `[0..31]`, and `[32..63]`. The original 192 fixture records remain exact prefixes; the fifth seed adds 48 independent cases. Inputs vary center positions, radii, radial perturbations, Bézier handle lengths, overlap placement, and independent winding direction.

The 240 cases contain 40 disjoint pairs, 40 contained pairs, and 160 partial-overlap pairs. The first 192 case records remain exact prefixes in both host fixtures. Each input header serializes all 76 coordinates so the C# test reconstructs each exact Rust input.

## Pinned graph behavior

For every case, the fixture records ordered point slots, directed edges, labels, controls, edge kinds, and successor indices resolved through public `following_edge_ref`. Rust Windows/MSVC and Linux Rust 1.100.1 have identical input records, row structure, topology, labels, and successor mappings. 286 numeric fields differ across hosts, with maximum absolute difference `4.35207425653061e-14`; host-specific fixtures preserve those values. The graph count distribution is 80 cases with 12 points/12 edges, 154 with 14 points/16 edges, one with 15 points/17 edges, and five with 16 points/20 edges. Seed `[32..63]` adds 16, 31, and one cases to the first, second, and fourth existing topology groups, respectively; it introduces no new point/edge-count tuple.

`GraphPathV080Tests.SeededIrregularSixCubicCollisionMatrixMatchesPinnedRustGraphs` compares all 240 complete graphs and asserts contiguous case IDs. The focused differential passes 1/1 on Windows and Linux. Full .NET 8 suites pass 1,745/1,745 on Windows and Linux with no skips. The original 192 cases remain an exact prefix of each expanded host fixture.

Windows fixture SHA-256: `2B9305994081EE6E61DE45BF72FB80FC3AD201B1B6E9903DD1C6CEDEDDDDF6FC`. Linux fixture SHA-256: `0210DBE695FA68971665233FA6E4FB44D92233622C9A1E0B31DBD97773149CB1`. LF-normalized generator SHA-256: `31A5FB668520A8A7AB2AD3E2CE71D460537DA0E55187182972DCEE5BB4AA0EA5`.

This expands the prior 192-case fixed-seed irregular pair sample by 48 cases from an independent seed; graph count/topology bins were unchanged, and the added sample found no mismatch. It does not establish parity for arbitrary random seeds, all collision topologies, or macOS floating-point output.
