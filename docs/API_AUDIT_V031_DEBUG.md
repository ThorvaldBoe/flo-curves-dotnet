# flo_curves 0.3.1 debug API audit

## Baseline and exports

The exact source baseline is upstream commit `fccd933942532562557be2a61a706ebc0a1f1888`; its manifest pins `roots` 0.0.6. `src/lib.rs` exposes `debug`; `src/debug/mod.rs` privately declares `path_to_string` and `graph_path_debug`, then re-exports their public functions. The module exports no public types or traits.

| Rust export | Source contract | C# V0_3_1 counterpart | Mapping |
| --- | --- | --- | --- |
| `bezier_path_to_rust_definition<C, P>(&P) -> String` | `C: Coordinate + Coordinate2D`, `P: BezierPath<Point=C>`; writes the start and each `(control1, control2, endpoint)` as a `BezierPathBuilder::<SimpleBezierPath>` Rust expression | `BezierDebugUtilities.BezierPathToRustDefinition<TPoint>(IBezierPath<TPoint>)`, `TPoint: struct, IVectorCoordinate2D<TPoint>` | Present. `&P` becomes an interface argument; the C# method materializes the path's segment enumeration as the same sequence of Rust builder calls. |
| `graph_path_svg_string<P>(&GraphPath<P, PathLabel>, Vec<(P,P)>) -> String` | `P: Coordinate + Coordinate2D`; serializes labeled graph edges and supplied rays as SVG diagnostics | `BezierDebugUtilities.GraphPathSvgString<TPoint>(GraphPath<TPoint, PathLabel>, IEnumerable<(TPoint Start,TPoint End)>)`, same 2D point constraint | Present. Rust's owned `Vec` maps to `IEnumerable`; no other graph label type is accepted by the source API. |

The helper modules are private implementation details. `GraphPathDebugFormatting` is a separate C# compatibility helper for Rust `Debug` implementations on graph values; it is not an export of `src/debug` and is not counted as coverage of `graph_path_svg_string`.

## Behavior and formatting

`bezier_path_to_rust_definition` writes `Coord2(x, y)` with the source coordinate's `Display` formatting, appends one `.curve_to` per path segment in path order, then `.build()`. It does not emit labels, closure metadata, or XML escaping. The C# formatter uses `RustFloatDisplay.Format`, preserves negative zero and Rust spellings for infinities/NaN, and follows the same segment order.

`graph_path_svg_string` obtains bounds from the graph's directed edges, translates the minimum to the origin, and scales the x extent to 1000. It emits uncategorised, visited, and interior edges first, then exterior edges; per-edge comments and indices follow that emitted order. Each edge adds a colored cubic path, endpoint marker, and index text. Each supplied ray adds a comment, collision count, extended red ray, then ordered cyan collision-edge paths, hit markers, and crossing-count text. The crossing sign is `signum(ray_direction · edge_normal)`, inverted for `PathDirection::Anticlockwise`. The edge index arrow in SVG text is entity-escaped as `&lt;-`. Numeric and path text use Rust `Display`, while C# uses the same compatibility float formatter. The implementation assumes an edge-bearing graph for meaningful bounds; zero-width or empty bounds are not validated by Rust.

The only text requiring markup escaping in this output is the literal edge-index arrow; coordinates, indices, and path labels are numeric. The C# code retains the `&lt;-` entity. The API accepts a typed `GraphPath<TPoint, PathLabel>`, so caller-provided arbitrary strings do not enter SVG text.

## Upstream tests and C# coverage

There is no `tests/debug.rs`, `tests/debug/` directory, or `#[cfg(test)]` block under `src/debug` at the exact commit. The functions have descriptive doc comments, not executable Rust examples or assertions. Therefore the source-to-C# comparisons below are based on the full function bodies rather than mistaken tests from `GraphPath` or `BezierPath` modules.

| Source behavior | C# coverage |
| --- | --- |
| Path start, ordered segment controls/endpoints, Rust builder syntax, decimal and special-float spellings | `DebugUtilitiesV031Tests.PathDiagnosticUsesRustDisplayFloatFormatting` checks generated syntax plus `1e-7`, `1e20`, negative zero, both infinities, and NaN. |
| Ray collision order and signed crossing accumulation for both path directions | `DebugUtilitiesV031Tests.GraphDiagnosticUsesTheLabeledPathDirectionForCrossingSigns` checks clockwise and anticlockwise labels and both crossing transitions. |
| SVG text escapes its edge-index arrow | `DebugUtilitiesV031Tests.GraphSvgDiagnosticEscapesTheEdgeArrowInText` now checks for `&lt;-` and rejects the unescaped literal arrow. |
| Rust `Debug` formatting of graph/edge values | `GraphPathDebugFormattingTests` covers this separate helper and is not used as evidence for the SVG utility. |

The module contains two named public functions and no additional public API. The C# utility exposes both with matching point and graph-label bounds. No missing public symbol or confirmed output behavior mismatch was found in this audit.
