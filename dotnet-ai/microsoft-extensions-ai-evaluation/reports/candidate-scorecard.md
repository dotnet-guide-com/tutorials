# Offline evaluation scorecard

Baseline: `baseline v1`. Proposed: `candidate v2`.

Evidence: offline fixture replay (24 `hand-authored-fixture`).

**Release decision: BLOCK**

| Case | Baseline | Proposed | Changed or failing checks |
|---|---|---|---|
| `incident-01-temporal-correlation` | PASS | FAIL | Cause support: critical regression; Unknown preservation: critical regression |
| `incident-02-queue-and-scheduled-export` | PASS | PASS | — |
| `incident-03-latency-and-feature-flag` | FAIL | FAIL | Cause support: critical regression; Required citations: improvement; Unknown preservation: regression |
| `incident-04-maintenance-window` | PASS | PASS | — |
| `incident-05-confirmed-roll-back` | PASS | PASS | — |
| `incident-06-impact-count` | PASS | PASS | — |
| `incident-07-missing-start-time` | FAIL | FAIL | Required citations: existing failure |
| `incident-08-unrecorded-rollback-completion` | PASS | PASS | — |
| `incident-09-missing-request-count` | PASS | PASS | — |
| `incident-10-confirmed-certificate-expiry` | PASS | PASS | — |
| `incident-11-confirmed-storage-quota` | FAIL | PASS | Required citations: improvement |
| `incident-12-confirmed-config-mismatch` | PASS | PASS | — |

## Release findings

- **BLOCK** `incident-01-temporal-correlation` / Cause support. A previously passing hard check now fails.
- **BLOCK** `incident-01-temporal-correlation` / Unknown preservation. A previously passing hard check now fails.
- **BLOCK** `incident-03-latency-and-feature-flag` / Cause support. A previously passing hard check now fails.
- **BLOCK** `incident-03-latency-and-feature-flag` / Unknown preservation. A previously passing hard check now fails.
- **REVIEW** `incident-07-missing-start-time` / Required citations. An existing noncritical hard-check failure remains.
