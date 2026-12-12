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

The exact release source contains one randomized unit test, `src/geo/space1.rs::test::random`. It builds 2,000 spaces, checks the non-overlapping representation with test-only `verify()`, verifies midpoint/end membership and `regions_in_range` coverage for each input range, and retrieves all values with a whole-space `data_in_region` query.

| Rust source test | C# coverage | Comparison scope |
| --- | --- | --- |
| `test::random` | `Space1DV080Tests.RandomizedRangeQueriesAgreeWithNaiveMembership` | Both run 2,000 generated spaces and check structural validity, midpoint/end membership, per-range coverage, and retrieval of every datum. The generators differ (`StdRng` seeded with `[0,1,...,31]` in Rust versus `System.Random(148902)` in C#), so this is independent property-style QA, not a same-input Rust differential. C# checks region lengths and ordering directly, covering the intent of test-only `verify()`. |

The other C# coverage in `tests/FloCurves.Tests/Space1DV080Tests.cs` checks a concrete overlap partition, half-open point queries and deduplicated range results, equal/inverted interval behavior, and clone behavior with mutable reference data. `EmptyAndInvertedQueryRangesMatchPinnedRustTraversal` now also compares four empty/inverted query ranges against the pinned Rust oracle: `[2,2)` and `[3,1)` return `a` and the `[0,4)` region; `[5,3)` and `[4,4)` return no data or regions. The behavior follows the release traversal, which begins at the query start and stops when a partition region start reaches the query end; it does not normalize query intervals. Clone tests verify a single clone per stored datum, independent data objects, preserved region handles, and empty-index cloning. These cases supplement the upstream randomized test; this audit does not claim every C# case is an upstream test translation or replace broader API and edge-case review.

Both the Rust randomized test and its C# counterpart generate at least 10 input intervals per space. The Rust source test does not directly check an empty `from_data` iterator. The supplemental `Space1DV080Tests.FromDataWithNoEntriesProducesAnEmptyIndex` now calls the public factory with no entries and verifies the empty data, partition, point query, and region queries, matching the pinned implementation's empty result. This closes the bounded factory call-shape gap; it is supplemental coverage rather than a translated Rust assertion.

The C# 0.8.0 surface maps every public Rust member listed above. The `Clone` derive uses a caller-supplied copier as the C# mapping for Rust's conditional `TData: Clone` bound; clone tests verify the stored-data and interval-handle structure. The source test helper and the language-level iterator/list adaptation are recorded so future API reviews do not mistake them for missing implementation.

## Non-goals for this audit

This is a bounded `Space1D` API and test-coverage review. It does not establish full `flo_curves` API completeness, prove all floating-point edge cases, or audit the distinct 0.3.1 implementation.

## 0.3.1 version boundary

The exact 0.3.1 tag (`fccd933942532562557be2a61a706ebc0a1f1888`) has no `Space1D` module or public type: `src/geo/mod.rs` exports only the geo, coordinate, and bounding-box modules. The C# helper is therefore placed under `FloCurves.Supplemental.V0_3_1.Geometry`, outside the pinned 0.3.1 baseline namespace. `VersionedApiBoundaryTests.GeometryHelpersAbsentFrom031BaselineRemainSupplemental` checks this boundary. This is a deliberate supplemental helper, not a missing 0.3.1 port API.
