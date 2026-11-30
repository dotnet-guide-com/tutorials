# Response provenance

Use a response fixture to tie saved response text to the incident case and the
prompt used or represented. The file contains a `provenance` object and a
`responseText` JSON string.

| Field | Meaning |
|---|---|
| `caseId` | Stable incident ID |
| `promptId` | Stable ID for the prompt |
| `promptVersion` | Version of that prompt |
| `promptHash` | Lowercase hexadecimal SHA-256 of the exact UTF-8 prompt text |
| `createdAt` | Fixture creation timestamp, with a UTC offset |
| `responseOrigin` | `captured-live` or `hand-authored-fixture` |
| `model` | Model recorded for a captured live response |
| `generationSettings` | Settings object recorded for a captured live response |

The loader checks the case ID, prompt ID, and version before comparing the
hash. A prompt edit invalidates a fixture even when the ID and version stay
the same. The hash includes whitespace, line endings, and any UTF-8 byte order
mark. Preserve the prompt files' bytes across environments. Load the same
prompt text for hashing and for model generation.

A `captured-live` response requires a model and a settings object.
A `hand-authored-fixture` has no model or generation settings. These are
declared origins. The hash verifies the prompt association. It does not
independently prove the response came from a model. Fresh generation, cache
retrieval, and offline replay describe how a run obtained a response.

The fixture stores raw response text so malformed model responses can
reach the response-contract check without being repaired or reformatted.

The files in [examples/provenance](../examples/provenance) contain a small
prompt and a matching hand-authored response for the temporal-correlation
case. They demonstrate fixture validation before the evaluator receives the
response. The complete baseline, candidate, and repaired sets live under `responses/`.
The report identifies their origin as hand-authored fixture replay.
