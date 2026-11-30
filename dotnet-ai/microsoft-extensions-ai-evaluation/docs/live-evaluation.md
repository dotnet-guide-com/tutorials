# Optional live evaluation

The separate runner uses an OpenAI-compatible chat endpoint. Pick an endpoint
and model supporting chat completions and JSON-object response format. The
generation model and settings are the same for baseline and candidate. The
system prompt is the variable. The case question, requested fact IDs, and
evidence are sent to the model. Evaluation expectations stay local.

## Start with one case

Set environment variables in PowerShell. This example assumes a compatible
server already listening on the local machine.

```powershell
$env:DOTNET_EVAL_ENDPOINT = 'http://127.0.0.1:43181/v1'
$env:DOTNET_EVAL_MODEL = 'qwen2.5-0.5b-instruct'

dotnet run --project src/LiveEvaluation -c Release -- . ../live-output incident-01-temporal-correlation
```

For a hosted endpoint, use its HTTPS API base, set its model ID, and supply
`DOTNET_EVAL_API_KEY` through your environment. Omit the final case ID to
generate responses for all 12 incidents with each prompt.

Set `DOTNET_EVAL_JUDGE_MODEL` to opt into coherence scoring on the same
endpoint. A second model ID is supported if the endpoint exposes one.
`CoherenceEvaluator` scores the readable summary of each response that
passes the JSON contract. The model may return no parseable score. The
report preserves that diagnostic and the run summary counts scored and
attempted evaluations. Coherence remains separate from factual correctness.
See the [Microsoft Learn evaluation walkthrough](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/evaluate-with-reporting).

## Read the artifacts

Each invocation creates a new run folder, whose path appears in the console.
The first request for each case and prompt must reach the generation client.
These responses are saved as `captured-live`, with prompt identity, model,
and generation settings. A repeat of the first request verifies a disk-cache
hit by checking both the response text and that the generation client received
no second call. The cache hit is counted separately.

The run writes `responses/`, `generation-cache/`, `reports/`, and a
`run-summary.json`. The summary appears after a complete run. Use the run
folder printed by the command:

```powershell
$run = '<run folder>'
dotnet tool install Microsoft.Extensions.AI.Evaluation.Console --version 10.11.1 --tool-path "$run/tools"
& "$run/tools/aieval.exe" report --path "$run/reports" --output "$run/evaluation-report.html"
```

The HTML report shows persisted hard checks and any coherence evaluations.
The original offline scorecards remain the reproducible fixture examples.

## Stage 10 verification

The full generation run used Qwen2.5-0.5B-Instruct on a local llama.cpp
server, build b7124, without a hosted API call. It produced 12 baseline
and 12 candidate captures, verified one repeated-request cache hit, and
persisted 24 hard-check scenario results. The HTML report was generated
with `aieval` 10.11.1. Five responses passed the response contract
(three baseline and two candidate). The remaining responses and their
contract failures were retained in the report.

The 0.5B coherence smoke run reached the judge twice, and the evaluator
persisted the two unparseable-score diagnostics. The deterministic test
suite also exercised the successful scoring path with scripted responses.

A separate single-case smoke test used Qwen2.5-0.5B-Instruct for generation
and Qwen2.5-1.5B-Instruct as the judge. Generation and cache checks passed.
The judge returned responses for both prompts. The evaluator again recorded
two unparseable scores in the generated HTML report. A usable live coherence
score was not verified with these local models.
