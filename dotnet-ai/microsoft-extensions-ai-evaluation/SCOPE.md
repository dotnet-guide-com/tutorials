# Sample scope

This sample teaches prompt regression testing with
`Microsoft.Extensions.AI.Evaluation`. It uses synthetic incident evidence
to show how an answer can improve one hard check and regress on another.

The sample includes 12 incidents, five deterministic checks, and three
sets of hand-authored responses tied to versioned prompts. Compare the
candidate and repaired prompts against the original baseline. The offline
policy applies to the structured response contract and the case evidence.
Read the free-text summary separately for unsupported claims.

The optional live runner captures separate model responses and writes
hard-check and optional coherence results. Its output is independent of the
committed offline scorecards. See the [live evidence](docs/live-evaluation.md)
for the limits of the verified models.
