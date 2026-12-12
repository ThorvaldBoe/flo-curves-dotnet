# flo_curves 0.8.0 GraphPath affine scale and translation audit

## Baseline

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its embedded source commit is `59e235e20cf1d2de919d257a9eead53f49671128`, and its manifest pins `roots` 0.0.8. The fixture generator creates three deterministic irregular six-cubic partial-overlap pairs from `rand` 0.9.5 `StdRng` seeds `[208..239]`, `[0..31]`, and `[80..111]`, then applies the same eight affine transforms and proportionally scaled collision accuracies to each pair.

## Transform coverage and source behavior

The 24 cases are eight transforms per pair: identity, scales 10 and 0.001, translation to `(1e8,-1e8)`, scale `1e-6`, scale `1e6`, translation to `(1e12,-1e12)`, and scale `1e3` with translation `(-1e9,1e9)`. The `1e-6` transform returns an empty graph for all three pairs. Identity results vary by pair (16 points/17 edges, 16/20, and 14/16), and the remaining transforms produce additional graph sizes and topologies. This confirms that topology is not assumed to remain invariant under scale changes.

Each case records all 76 original path coordinates, transform and accuracy, graph point slots, ordered edges, labels, controls, edge kinds, and following-edge references. Both affine C# tests assert the canonical successor index for every edge. Windows/MSVC and Linux Rust fixtures had identical edge order, endpoints, labels, and kinds; successor ordinals generated from exact-source Windows output were added to both host fixtures from that verified common topology. Native Linux Rust successor mapping has not been independently regenerated. Each fixture contains 24 cases and 1,151 rows. Existing numeric payload is unchanged; host-specific geometry remains in separate fixtures. The two focused affine tests and full Windows .NET 8 Release suite pass (1,752/1,752).

The Windows fixture SHA-256 is `9FEDBC9F366C838F06AC856849E723868257AFCD7A15E8495881C85B294AA3E6`; the Linux fixture SHA-256 is `0E99BE936E234401060713379B612CDB52774A5C885E350B56B9DBC4838773B1`. The generator LF-normalized SHA-256 is `A87DCFDE6DFE0868E645A3BAD86CB13F21B8E897A999C23D4CE847985A437D2B`. The generator used a disposable published-archive extraction; no upstream files or source archive were changed.

The missing affine successor-link assertion is resolved for these 28 cases. Wider seed and shape families and macOS output comparison remain open.
