# flo_curves 0.8.0 GraphPath affine scale and translation audit

## Baseline

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its embedded source commit is `59e235e20cf1d2de919d257a9eead53f49671128`, and its manifest pins `roots` 0.0.8. The fixture generator creates one deterministic irregular six-cubic partial-overlap pair from `StdRng` seed `[208..239]`, then applies eight affine transforms and proportionally scaled collision accuracies.

## Transform coverage and source behavior

The eight cases include the original identity transform, scales 10 and 0.001, translation to `(1e8,-1e8)`, and four additions: scale `1e-6`, scale `1e6`, translation to `(1e12,-1e12)`, and scale `1e3` with translation `(-1e9,1e9)`. The `1e-6` case returns an empty graph (0 points, 0 edges) in Rust on both hosts, while the existing `0.001` case returns 16 points and 22 edges. The other six cases return 14 points and 16 edges. This confirms that topology is not assumed to remain invariant under scale changes.

Each case records all 76 original path coordinates, transform and accuracy, graph point slots, ordered edges, labels, controls, edge kinds, and following-edge references. C# reconstructs the same inputs and compares the full graph. Windows/MSVC and Linux Rust 1.100.1 outputs have identical row structure, graph topology, and labels. Eighteen numeric fields differ across hosts, only in the large-translation and `1e6` scale cases; the maximum absolute difference is `4.2840838432312e-8`. The C# differential passes 1/1 on Windows and Linux. Full .NET 8 Release suites pass 1,713/1,713 on both hosts without failures or skips.

The Windows fixture SHA-256 is `EF3CBB1A427BA565CB0C56F8CD20EF15A9D46E47C0C205FEFA3007628FA6C02D`; the Linux fixture SHA-256 is `608686538790901D85CBC6AAD78C6D1770939827D417D054846F1904D67221F1`. The generator's LF-normalized SHA-256 is `21CCAEA4CDADCB1CD130CF2327329719433EBB153F9C10E6894E6C446AA3B8B9`. The generator used a disposable published-archive extraction; no upstream files or source archive were changed.

This extends scale and translation coverage for one irregular collision geometry. Broader randomized path-pair distributions and macOS output comparison remain open.
