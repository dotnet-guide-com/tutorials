# Evaluation release policy

The DOTNET GUIDE sample applies the policy to each incident and hard check.
A `BLOCK` finding takes precedence over `REVIEW`. An improvement is shown
in the comparison and cannot offset a blocker.

| Baseline check | Candidate check | Candidate severity | Impact |
|---|---|---|---|
| Pass | Pass | — | None |
| Fail | Pass | — | Improvement |
| Pass | Fail | Either | **BLOCK**, new hard-check regression |
| Fail | Fail | Critical | **BLOCK**, critical failure remains |
| Fail | Fail | Noncritical | **REVIEW**, noncritical failure remains |
| Unevaluated | Fail | Critical | **BLOCK**, critical candidate failure |
| Unevaluated | Fail | Noncritical | **REVIEW**, comparison needs a baseline result |
| Any | Unevaluated | — | **REVIEW**, candidate has an unevaluated check |

`SHIP` requires a passing candidate result for every expected hard check
and no optional quality concern. When a candidate passes a check that the
baseline could not evaluate, there is no current failure to investigate on
that check. Its comparison is still marked `NotComparable`.

For a full release decision, the expected coverage is all 12 incidents and
all five hard checks. A missing result calls for `REVIEW` unless another
result already requires `BLOCK`. Duplicate or unexpected result keys are
input errors. Keep the original baseline for the candidate and repaired
release decisions. A direct candidate-to-repaired comparison can illustrate
what the fix changed.

A caller can supply an optional, human-readable quality concern. It prompts
review if the candidate otherwise qualifies to ship. This policy does not
calculate quality scores or assign a universal threshold.

The feature-flag example shows the rule in action. The citation check
improves, but cause support regresses and the release decision is `BLOCK`.
