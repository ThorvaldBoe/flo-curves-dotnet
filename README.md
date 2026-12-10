# flo-curves-dotnet

Independent C# porting project for [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves).

The target preserves two Rust behavior baselines: 0.3.1 and the 0.8.0 crate release source commit. The port covers coordinate, line, Bézier, path arithmetic and graph, rasterization, and vectorization APIs across the two versioned namespaces. As of 2026-12-10, the full Windows .NET 8 Release suite passes 1,693/1,693 with no skips. The network-disabled Linux Docker .NET 8 Release checkpoint passed 1,692/1,692 at commit `ef1cd21` using the local NuGet cache; only online vulnerability metadata was unavailable. Coverage includes source-faithful concave-fill callbacks and PathContour span-bound corrections. Exact-source curve-length matrices pin both version-specific estimators and the 0.8.0 minimum-error boundary; concave-fill coverage includes seed boundaries and source-faithful gap-omission callbacks. This is substantial but incomplete parity work: macOS and remaining source/API gaps are still under review. See [PORTING_PLAN.md](PORTING_PLAN.md) for pinned commits, known version differences, licensing evidence, QA scope, and milestones. A partial pinned-source API comparison is in [docs/API_DIFFERENCES.md](docs/API_DIFFERENCES.md).

License profile: Apache-2.0. See [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
