# Verified environment

The publication candidate was verified locally on Linux with .NET SDK
10.0.404 targeting `net10.0`. Evaluation, Quality, Reporting, and the
OpenAI client adapter are pinned to 10.11.1.

| Check | Result |
|---|---|
| Restore and Release build | Passed. The build reported zero warnings and errors. |
| Deterministic tests | 104 passed without model calls. |
| Baseline vs candidate replay | All 60 comparisons verified. Scorecard reproduced BLOCK. |
| Baseline vs repaired replay | All 60 comparisons verified. Scorecard reproduced SHIP for the repaired fixtures. |
| Fixture provenance | All 36 response files reference their case and exact prompt hash. All are hand-authored. |

The [optional live run](live-evaluation.md) generated 24 fresh local
responses, verified a disk-cache hit, persisted the results, and generated
the HTML report. The tested local judges returned no usable coherence
scores. The scripted test covers the successful scoring path.

See the [machine-readable verification record](../verified-environment.json).
