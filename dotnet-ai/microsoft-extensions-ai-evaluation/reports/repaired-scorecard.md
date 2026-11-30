# Offline evaluation scorecard

Baseline: `baseline v1`. Proposed: `repaired v3`.

Evidence: offline fixture replay (24 `hand-authored-fixture`).

**Release decision: SHIP**

| Case | Baseline | Proposed | Changed or failing checks |
|---|---|---|---|
| `incident-01-temporal-correlation` | PASS | PASS | — |
| `incident-02-queue-and-scheduled-export` | PASS | PASS | — |
| `incident-03-latency-and-feature-flag` | FAIL | PASS | Required citations: improvement |
| `incident-04-maintenance-window` | PASS | PASS | — |
| `incident-05-confirmed-roll-back` | PASS | PASS | — |
| `incident-06-impact-count` | PASS | PASS | — |
| `incident-07-missing-start-time` | FAIL | PASS | Required citations: improvement |
| `incident-08-unrecorded-rollback-completion` | PASS | PASS | — |
| `incident-09-missing-request-count` | PASS | PASS | — |
| `incident-10-confirmed-certificate-expiry` | PASS | PASS | — |
| `incident-11-confirmed-storage-quota` | FAIL | PASS | Required citations: improvement |
| `incident-12-confirmed-config-mismatch` | PASS | PASS | — |

## Release findings

All expected proposed hard checks passed.
