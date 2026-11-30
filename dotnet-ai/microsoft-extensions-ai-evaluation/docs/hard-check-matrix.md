# Hard-check matrix

The release decision compares 12 cases across five hard checks, for 60
paired results per proposal. The [candidate scorecard](../reports/candidate-scorecard.md)
and [repaired scorecard](../reports/repaired-scorecard.md) show the failing
or changed checks for each case. The tests verify all 60 transitions for
both proposals.

In the feature-flag case, both baseline and candidate fail overall.
Required citations improve from FAIL to PASS. Cause support regresses from
PASS to FAIL because the candidate treats timing as proof. Unknown
preservation also regresses. The release policy records the improvement
and returns BLOCK for the regressions.

A missing or unevaluated row is different from a failing row. See the
[evaluation policy](evaluation-policy.md) for how incomplete coverage and
critical findings affect the decision.
