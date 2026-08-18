# Operator Contract Boundary

## Important scope note

The exercise brief says the telecom operator is supplied as a deterministic scaffold and must not be modified. That scaffold was not present in the materials used to generate this repository. Therefore:

- `IOperatorClient` is the stable application boundary;
- `Infrastructure/Operator/OperatorClient.cs` contains the isolated provisional wire mapping;
- `tools/dev-operator-simulator` exists only to make this repository independently runnable;
- before official submission, align only the adapter/tests with the real scaffold contract instead of changing domain behavior to fit the simulator.

## Application outcomes

The application intentionally understands only three semantic outcomes:

- `Succeeded`: positive proof that the vend committed.
- `DefiniteFailure`: proof that the operator did not/should not process it.
- `Indeterminate`: no reliable proof either way.

A timeout after dispatch is always indeterminate unless the actual operator contract provides an authoritative status query/reference proving otherwise.

## Development simulator

The local simulator uses the MSISDN suffix only to expose deterministic scenarios:

| Suffix | Behavior |
|---|---|
| other | immediate success |
| `1111` | HTTP 400 explicit rejection |
| `2222` | records a commit then delays 5 seconds, exceeding API timeout |
| `3333` | HTTP 200 with malformed JSON |
| `4444` | HTTP 503 with unknown processing status |

The simulator is deliberately not used in application unit/integration tests; tests inject `IOperatorClient` deterministically and use real PostgreSQL for the concurrency boundary.

## Retry rule

There is no generic HTTP retry policy on the vend call. Retries may be introduced only where the official operator semantics prove they cannot duplicate financial value (for example, if the operator itself supports the same durable idempotency key and formally guarantees replay safety).
