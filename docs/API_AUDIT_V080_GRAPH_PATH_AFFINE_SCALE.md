# flo_curves 0.8.0 GraphPath affine scale and translation audit

## Baseline

This differential uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its embedded source commit is `59e235e20cf1d2de919d257a9eead53f49671128`, and its manifest pins `roots` 0.0.8. The fixture generator creates three deterministic irregular six-cubic partial-overlap pairs from `rand` 0.9.5 `StdRng` seeds `[208..239]`, `[0..31]`, and `[80..111]`, then applies the same eight affine transforms and proportionally scaled collision accuracies to each pair.

## Transform coverage and source behavior

The 24 cases are eight transforms per pair: identity, scales 10 and 0.001, translation to `(1e8,-1e8)`, scale `1e-6`, scale `1e6`, translation to `(1e12,-1e12)`, and scale `1e3` with translation `(-1e9,1e9)`. The `1e-6` transform returns an empty graph for all three pairs. Identity results vary by pair (16 points/17 edges, 16/20, and 14/16), and the remaining transforms produce additional graph sizes and topologies. This confirms that topology is not assumed to remain invariant under scale changes.

Each case records all 76 original path coordinates, transform and accuracy, graph point slots, ordered edges, labels, controls, and edge kinds. These affine fixtures do not serialize following-edge references, and the two affine C# tests do not assert them; this is an explicit follow-up under FLO-003. The current comparisons cover graph counts, ordered point and edge data, labels, controls, and kinds. Each host fixture contains 24 cases and 761 rows. Windows/MSVC and Linux Rust 1.100.1 outputs have identical row structure, graph point and edge counts, edge topology, and labels; numeric fields are stored per host. The focused C# differential and full .NET 8 Release suites pass on both Windows and Linux; the full suites pass 1,744/1,744 without failures or skips.

The Windows fixture SHA-256 is `1039916C03EFF4433A227C6906600B31DCE44F8985380247716736137FC8EDA0`; the Linux fixture SHA-256 is `1029D80A89426AEEC8C06BD0D75084AEF17AE3B13A2DBA42E1B7AB2BF92CEBF6`. The generator's LF-normalized SHA-256 is `9DEAB5D86BA7C7BB8DA8AA8B8A722EB66DF6EE3C6397D1B991FF5ADF28CDE78E`. The generator used a disposable published-archive extraction; no upstream files or source archive were changed.

This extends scale and translation coverage across three independent irregular collision geometries. Wider seed and shape families and macOS output comparison remain open.
