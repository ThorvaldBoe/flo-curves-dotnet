# FLO-012: crate-wide API and active-test reconciliation

**Triage:** audit-completion gap; no missing public symbol or runtime mismatch is asserted.  
**Phase:** Phase 1 inventory work.

## Baselines

- `flo_curves` 0.3.1: tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; manifest dependency `roots` 0.0.6.
- `flo_curves` 0.8.0: published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; manifest dependency `roots` 0.0.8.

## Gap

The versioned [0.3.1 public-surface inventory](../API_AUDIT_V031_PUBLIC_SURFACE.md) and [0.8.0 public-surface index](../API_AUDIT_V080_PUBLIC_SURFACE.md) describe their export areas and link to many detailed audits. The aggregate [API differences](../API_DIFFERENCES.md#remaining-audit-work) still says the full two-baseline item-by-item signature/behavior review and complete source-test inventory are unfinished. A module/export map does not itself establish that each public overload, generic constraint, default method, observable edge case, and active upstream test assertion is reconciled to C# evidence. The 0.8.0 crate archive also omits `tests/`, so its active test inventory must retain its embedded source-commit provenance.

This is an audit deliverable gap, not evidence that a particular C# member or test is missing.

## Work to close Phase 1

1. Walk every public export and publicly reachable declaration from each exact baseline, including overloads, generic bounds, default trait methods, and version-specific module presence.
2. Walk every active upstream test assertion, distinguishing discovered Cargo tests from unreferenced files, ignored tests, commented assertions, and tests that cannot run on the host.
3. Link each item to its focused audit, implementation mapping, and relevant behavioral test/oracle; record explicit supplemental C# members outside the baseline surface.
4. Mark each unresolved item as a bounded follow-up issue or document why it is non-actionable; reconcile stale aggregate statements against the focused audits.
5. Record final per-baseline counts and the exact source identity used, including the 0.8.0 archive/source-commit distinction.

## Phase 1 acceptance

The export and active-test matrices have no untriaged rows for either baseline. Every non-mapped row has a specific disposition and rationale; uncertain behavior is preserved as an issue rather than silently treated as parity. The aggregate overview links to the completed matrices and states remaining environment limits such as native macOS validation.

**Dependencies:** relies on the focused audit notes and exact-source/test inventories. It can proceed independently of phase-two fixes, though a newly discovered discrepancy may add or refine a follow-up issue.
