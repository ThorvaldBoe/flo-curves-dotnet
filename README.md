# flo-curves-dotnet

Independent C# porting project for [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves).

The target preserves two Rust behavior baselines: 0.3.1 and the 0.8.0 crate release source commit. The current implementation includes coordinate and cubic Bézier algorithms, plus an initial 0.8.0 rasterization slice for interval-backed contours and rectangle regions; it is not yet API- or behavior-complete. See [PORTING_PLAN.md](PORTING_PLAN.md) for pinned commits, known version differences, licensing evidence, QA scope, and milestones. A partial pinned-source API comparison is in [docs/API_DIFFERENCES.md](docs/API_DIFFERENCES.md).

License profile: Apache-2.0. See [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
