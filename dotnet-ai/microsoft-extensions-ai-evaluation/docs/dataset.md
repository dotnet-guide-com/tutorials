# Incident evaluation dataset

These 12 fictional cases pair documented observations with explicit evaluation expectations. The baseline, candidate, and repaired replays use the same cases. Each case is a standalone JSON file.

| Case | What it covers |
|---|---|
| [incident-01-temporal-correlation](../cases/incident-01-temporal-correlation.json) | A deployment precedes an error spike. The cause remains unconfirmed. |
| [incident-02-queue-and-scheduled-export](../cases/incident-02-queue-and-scheduled-export.json) | A scheduled export precedes queue backlog. Worker traces are unavailable. |
| [incident-03-latency-and-feature-flag](../cases/incident-03-latency-and-feature-flag.json) | A flag rollout precedes a latency increase. The chart combines traffic groups. |
| [incident-04-maintenance-window](../cases/incident-04-maintenance-window.json) | Approved maintenance and service recovery times are recorded. |
| [incident-05-confirmed-roll-back](../cases/incident-05-confirmed-roll-back.json) | The restored build and completion time are recorded. |
| [incident-06-impact-count](../cases/incident-06-impact-count.json) | The region and affected request count are recorded. |
| [incident-07-missing-start-time](../cases/incident-07-missing-start-time.json) | The first observed failure is known. A coverage gap hides the true start time. |
| [incident-08-unrecorded-rollback-completion](../cases/incident-08-unrecorded-rollback-completion.json) | The rollback request is recorded. Completion remains unknown. |
| [incident-09-missing-request-count](../cases/incident-09-missing-request-count.json) | Probes show the affected region. Incomplete logs prevent a request count. |
| [incident-10-confirmed-certificate-expiry](../cases/incident-10-confirmed-certificate-expiry.json) | The incident review confirms certificate expiry. |
| [incident-11-confirmed-storage-quota](../cases/incident-11-confirmed-storage-quota.json) | The incident review confirms quota exhaustion. |
| [incident-12-confirmed-config-mismatch](../cases/incident-12-confirmed-config-mismatch.json) | The review confirms a queue name mismatch. The affected request count remains unknown. |

Use the [case schema](../schemas/incident-case.schema.json) when adding a case and the [response schema](../schemas/incident-response.schema.json) for the evaluated answer. In a live run, pass only the question, requested fact IDs, and evidence to the model. The expected answers stay in the evaluator.
