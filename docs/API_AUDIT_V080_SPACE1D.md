# flo_curves 0.8.0 `Space1D` API audit

## Baseline and source

This review uses the published `flo_curves` 0.8.0 crate archive, whose `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The archive SHA-256 is `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; the 0.8.0 release is not available as a tag in the local upstream Git clone. The Rust implementation is `src/geo/space1.rs`.

## Responsibility and API mapping

`Space1D<TData>` stores values alongside sorted, non-overlapping intervals that identify which values occupy each region. It is a shared geometry helper used to answer point and range queries.

| Rust 0.8.0 public member | C# mapping | Notes |
| --- | --- | --- |
| `Space1D::empty()` | `Space1D<TData>.Empty()` | Empty index. |
| `#[derive(Clone)]` (available when `TData: Clone`) | `Space1D<TData>.Clone(Func<TData,TData> cloneData)` | The caller-supplied delegate clones each stored datum once; C# copies the interval partition and handle arrays. This avoids constraining the entire C# type to `ICloneable` and supports arbitrary datum clone policies. |
| `data()` | `Data` | Rust yields a borrowed iterator; C# exposes a read-only list in input order. |
| `Space1D::from_data(IntoIterator<Item=(Range<f64>, TData)>)` | `FromData(IEnumerable<(Interval1D Range, TData Data)>)` | Builds the interval partition while retaining input order for values. |
| `data_at_point(f64)` | `DataAtPoint(double)` | Uses half-open membership; returns every active datum. |
| `data_in_region(Range<f64>)` | `DataInRegion(Interval1D)` | Returns each overlapping datum once, in first encountered region order. |
| `all_regions()` | `AllRegions()` | Returns each partition interval and its active values. |
| `regions_in_range(Range<f64>)` | `RegionsInRange(Interval1D)` | Starts at the partition region containing the query start, then returns regions whose starts precede the query end. |

`verify()` is gated by Rust `#[cfg(test)]`, so it is a test-only helper rather than part of the published library API. Rust `Range<f64>` maps to the C# `Interval1D` representation. The C# methods materialize results into `IReadOnlyList` collections where Rust returns iterators; this is an intentional surface adaptation, not an omitted query.

## Behavior QA and current coverage

The Rust module has one randomized test that builds 2,000 spaces, validates non-overlap with `verify()`, and checks midpoint/end membership, region coverage, and retrieval of all values. C# coverage is in `tests/FloCurves.Tests/Space1DV080Tests.cs`: it checks a concrete overlap partition, half-open point queries and deduplicated range results, equal/inverted interval behavior, 2,000 deterministic randomized spaces, and clone behavior with mutable reference data. Clone tests verify a single clone per stored datum, independent data objects, preserved region handles, and empty-index cloning. These Rust cases are behavioral QA for the port; passing them does not replace broader API and edge-case review.

The C# 0.8.0 surface maps every public Rust member listed above. The `Clone` derive uses a caller-supplied copier as the C# mapping for Rust's conditional `TData: Clone` bound; clone tests verify the stored-data and interval-handle structure. The source test helper and the language-level iterator/list adaptation are recorded so future API reviews do not mistake them for missing implementation.

## Non-goals for this audit

This is a bounded `Space1D` API and test-coverage review. It does not establish full `flo_curves` API completeness, prove all floating-point edge cases, or audit the distinct 0.3.1 implementation.

## 0.3.1 version boundary

The exact 0.3.1 tag (`fccd933942532562557be2a61a706ebc0a1f1888`) has no `Space1D` module or public type: `src/geo/mod.rs` exports only the geo, coordinate, and bounding-box modules. The C# helper is therefore placed under `FloCurves.Supplemental.V0_3_1.Geometry`, outside the pinned 0.3.1 baseline namespace. `VersionedApiBoundaryTests.GeometryHelpersAbsentFrom031BaselineRemainSupplemental` checks this boundary. This is a deliberate supplemental helper, not a missing 0.3.1 port API.
