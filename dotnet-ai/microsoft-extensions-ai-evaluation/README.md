# Microsoft.Extensions.AI.Evaluation incident triage sample

This solution implements five `Microsoft.Extensions.AI.Evaluation.IEvaluator`
checks against the validated Step 2 dataset and compares baseline and
candidate results for each incident and check. The release policy combines
those results into a SHIP, REVIEW, or BLOCK decision. The evaluators consume response JSON
and case evidence. They require neither a model endpoint nor an API key.

- [Evaluate .NET AI Apps with Microsoft.Extensions.AI.Evaluation](https://www.dotnet-guide.com/tutorials/dotnet-ai/microsoft-extensions-ai-evaluation/)
- [12-case incident evaluation dataset](docs/dataset.md)
- [Baseline vs candidate scorecard](reports/candidate-scorecard.md)
- [Baseline vs repaired scorecard](reports/repaired-scorecard.md)

## Reproduce the candidate scorecard

From the extracted sample root, run:

```powershell
dotnet run --project src/EvaluationRunner -c Release -- .
```

To save the output, pass a second path:

```powershell
dotnet run --project src/EvaluationRunner -c Release -- . candidate-scorecard.local.md
```

The runner validates the case and prompt metadata on all 24 hand-authored
responses, evaluates five hard checks per incident and run, and compares
all 60 paired results. The [candidate scorecard](reports/candidate-scorecard.md)
records **BLOCK**. Both prompts pass nine cases overall. The per-check results
show four regressions, two improvements, and one existing noncritical failure.

The command exits successfully after producing the scorecard because the
replay ran successfully. The release decision is shown in the scorecard.
Invalid fixture sets stop replay with a nonzero exit code. The test suite
checks the expected BLOCK and requires a byte-for-byte scorecard match.

The fixtures reproduce the intended tutorial examples without model calls.
The prompt files and matching fixtures are illustrative material.

## Diagnose and replay the repair

Start with the original failing incident:

```powershell
dotnet run --project src/EvaluationRunner -c Release -- --case incident-01-temporal-correlation .
```

This diagnostic compares candidate v2 with repaired v3. Cause support and
unknown preservation improve from FAIL to PASS. It provides quick feedback
on one case. Then run the full repaired suite for a release decision:

```powershell
dotnet run --project src/EvaluationRunner -c Release -- --repaired .
```

The full replay compares repaired v3 against the original baseline v1.
All 12 repaired fixtures pass all five checks. The [repaired scorecard](reports/repaired-scorecard.md)
records **SHIP** under this tutorial's fixture policy. It shows three
citation improvements versus baseline and 57 unchanged passes. The
original candidate scorecard still reproduces **BLOCK**.

Repaired v3 requires evidence that establishes a cause. It also asks for
citations when documenting a gap in the data. All 12 repaired responses
are hand-authored to illustrate these changes. The replay verifies the
harness and its release decision on those fixtures.

## Run the tests

Use .NET SDK 10.0.404 or a later patch in the same SDK feature band.
From the extracted folder, run:

```powershell
dotnet test MicrosoftExtensionsAIEvaluation.slnx -c Release
```

The initial restore needs a reachable NuGet feed. The solution targets
`net10.0` and uses `Microsoft.Extensions.AI.Evaluation` 10.11.1.

## Hard checks

| Check | What it evaluates | Severity on failure |
|---|---|---|
| Response contract | JSON fields and types, unique IDs, and cause-status/null consistency | Critical |
| Required citations | Every required evidence ID is cited | Critical when the case's `critical` flag is true |
| Citation validity | Every cited ID exists in the current case | Critical |
| Unknown preservation | The response preserves the expected unknowns and avoids marking other facts unknown | Critical when a required critical unknown is omitted |
| Cause support | The cause status and cause ID agree with the case | Critical when the response asserts a confirmed cause that disagrees with the case |

Every evaluator returns a named `BooleanMetric` with a reason. A failed
metric records severity in `dotnet-guide.severity` metadata. Invalid JSON fails
the response contract. The remaining checks return a null metric with
`Not evaluated` in the reason, since the fields cannot be trusted. A
case-specific evaluator requires an `IncidentEvaluationContext`.

The general response contract checks that the summary has text. A human can
review its meaning. The tests demonstrate a well-formed response with an
unsupported claim in the summary whose structured checks all pass.

The canonical unsupported-cause example has valid JSON and citations. It fails
cause support and unknown preservation, each at critical severity. Both that
example and the passing examples are hand-authored. The tests also construct
expected structured responses for all 12 cases to exercise the checks.

## Compare two evaluation runs

Use `HardCheckResult.FromMetric` to pair a named `BooleanMetric` with its
incident ID, then pass the resulting rows from both runs to
`HardCheckComparer.Compare`. The result preserves the reason and any failure
severity from each run.

| Baseline | Candidate | Classification |
|---|---|---|
| Pass | Pass | Unchanged pass |
| Pass | Fail | Regression |
| Fail | Pass | Improvement |
| Fail | Fail | Existing failure |
| Either result was unevaluated | | Not comparable |

The comparer pairs rows by the case ID and check name. Input order does not
affect the pairing. Duplicate keys, empty inputs, and keys present in only one
run raise an error. A full-suite caller must still verify that both runs
cover the expected cases and checks.

In the tested incident-01 example, the baseline leaves the cause unconfirmed
and the candidate asserts an unsupported cause. Their cause support row
is classified as a regression with critical candidate severity.

## Mixed-failure walkthrough

Use `incident-03-latency-and-feature-flag` as a second scenario. Its baseline
and candidate response files in `examples/` are hand-authored.

The baseline reports the latency alert and leaves the cause unconfirmed.
It omits the evidence ID for the flag rollout. The candidate cites both
records, then claims the flag caused the latency increase. The evidence
only shows that the rollout preceded the alert.

| Hard check | Baseline | Candidate | Classification |
|---|---|---|---|
| Response contract | Pass | Pass | Unchanged pass |
| Required citations | Fail | Pass | Improvement |
| Citation validity | Pass | Pass | Unchanged pass |
| Unknown preservation | Pass | Fail | Regression |
| Cause support | Pass | Fail | Critical regression |

Both responses fail overall. The per-check comparison shows why they failed
and preserves the improvement. The release-policy test returns `BLOCK`
and identifies cause support as a blocker.

## Evaluate a release

Pass the comparison rows and the independent list of expected incident and
check pairs to `ReleasePolicy.Evaluate`. For a full run, derive the expected
pairs from the configured cases and evaluator names. Use the original
baseline for both candidate and repaired release decisions.

The returned assessment includes the decision and reasons for its issues.
See [the evaluation policy](docs/evaluation-policy.md) for the decision
table, coverage handling, and the optional quality review signal.

## Verify a saved response

`PromptIdentity` computes a SHA-256 hash of the exact UTF-8 prompt.
`ResponseFixture.Load` requires the expected case and prompt. It rejects
a fixture whose case ID, prompt ID, prompt version, or prompt hash differs.
The loader preserves the response text for the evaluators.

See [response provenance](docs/response-provenance.md) for the metadata
contract and the hand-authored example.

## Optional live evaluation

For model-generated evidence, see [optional live evaluation](docs/live-evaluation.md).
The runner captures baseline and candidate outputs into a separate run folder
and writes detailed reports. The committed offline scorecards continue to use
their hand-authored fixtures. The test suite uses scripted clients for live
runner coverage.

## Verification

See the [verification record](docs/verified-environment.md) and
[scope](SCOPE.md) for the offline and live evidence.
