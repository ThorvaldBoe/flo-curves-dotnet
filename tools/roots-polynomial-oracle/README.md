# Randomized roots oracle

This small Rust test tool writes the polynomial-root fixtures consumed by `PolynomialRootRandomOracleTests`. It calls the published `roots` crate releases 0.0.6 and 0.0.8 side by side; the checked-in `Cargo.lock` pins both exact versions and registry checksums.

From this directory, run the standard corpus:

```sh
cargo run --release --locked --bin roots_polynomial_oracle > ../../tests/FloCurves.Tests/Fixtures/roots-polynomial-random-rust-0.0.6-0.0.8.csv
```

Run the wider stress corpus:

```sh
cargo run --release --locked --bin stress > ../../tests/FloCurves.Tests/Fixtures/roots-polynomial-stress-rust-0.0.6-0.0.8.csv
```

The standard generator emits 512 quadratic and 512 cubic inputs with a fixed xorshift seed. Families include factored real-root polynomials, repeated and near-repeated roots, complex-conjugate pairs, depressed and normalized cubics, random coefficients, and zero-leading-coefficient quadratics. Coefficient scales span 1e-100..1e100 for quadratics and 1e-30..1e30 for cubics.

The stress generator adds another 512 quadratic and 512 cubic inputs with independent coefficient exponents, disparate root magnitudes, near-repeated roots, and zero-leading/depressed/normalized dispatch cases. It uses xorshift seed `0xBB67AE8584CAA73B`, spans 1e-120..1e120 for quadratic coefficients and 1e-30..1e30 for general cubic coefficients, and constructs roots across roughly 1e-40..1e40 for quadratics and 1e-8..1e8 for cubics. The stress test requires exact root counts for every row and compares values where the published root itself has normalized polynomial residual at most 1e-10; closed-form roots with larger residuals are classified as numerically unstable instead of treating platform-specific libm output as a reliable value.

The crates.io package checksums are recorded in the root `baselines/roots-0.0.6.crate` and `baselines/roots-0.0.8.crate` archives and `THIRD_PARTY_NOTICES.md`.

Fixture SHA-256:

- Standard: `E38DB16546BDC81800859F05D3E6CB8544FEF740D7D7AC531D5292A41EF51EAA`
- Stress: `1BD5A684192D87E46FB19210D16B4BD5953467DA7C0339A37F682954C348327C`
