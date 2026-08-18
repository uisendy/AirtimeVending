# Business Requirements Document

## 1. Purpose

This document describes the business need, delivery scope, and expected behaviour of the Airtime Vending Service. It is written for a reviewer, product owner, engineer, or operations colleague who needs to understand what the service does and what evidence it should produce.

The immediate goal is a safe API for an agent application to request airtime for a customer. The service must remain correct when that application retries on an unreliable mobile network and when the telecom operator does not provide a conclusive response.

## 2. Inputs

The project is based on the supplied take-home brief and its constraints:

- vend request fields: client reference, MSISDN, network, and amount;
- aggressive retries and ten concurrent copies of the same request;
- PostgreSQL-backed, balanced accounting entries using integer minor units;
- distinct operator outcomes, including a timeout after a possible remote commit;
- shared API-key authentication and a one-command Docker run path.

The official operator scaffold was not included in this workspace. The local simulator is an operational aid for repeatable review, not a substitute for final contract testing.

## 3. Scope

### In scope

- Create and retrieve an airtime vend.
- Detect exact duplicate requests through a durable client reference.
- Reject reuse of a reference with different business data.
- Persist an explicit transaction state and operator attempt.
- Record reservation, capture, and release accounting movements.
- Demonstrate journal balance through the API and database constraint.
- Provide browser-accessible API documentation and assessment scenarios.
- Run locally with Docker Compose.

### Out of scope for this delivery

- Agent onboarding, per-agent wallets, available-balance checks, funding, commissions, and settlements.
- Multiple telecom operators or currencies.
- User accounts, RBAC, OAuth, or production-grade API-gateway policy.
- An automatic reconciliation worker or settlement-file import.
- Cloud infrastructure, deployment pipelines, and monitoring platform configuration.

These are intentionally excluded rather than implied. The data model and states leave room to add them safely.

## 4. Business requirements

| ID | Requirement | Expected output |
|---|---|---|
| BR-01 | An agent application can request airtime with a reference, recipient, network, and amount. | A durable transaction record and an API response. |
| BR-02 | Retrying the same request must not issue airtime twice. | Existing transaction returned; no second operator call. |
| BR-03 | The same reference with changed business data is not silently accepted. | `409 Conflict` and original transaction preserved. |
| BR-04 | Every value movement is traceable and balanced. | Reservation, Capture, or Release journal entries with equal debit/credit totals. |
| BR-05 | Money is stored and calculated in integer minor units. | No floating-point amount or balance fields. |
| BR-06 | Operations can distinguish success, definite failure, and unknown outcomes. | Explicit vend and operator-attempt states. |
| BR-07 | An uncertain operator result is not guessed or blindly retried. | `ReconciliationRequired` state and retained reservation. |
| BR-08 | A reviewer can exercise and inspect the service locally. | Docker Compose, Swagger UI, scenario catalogue, and ledger endpoint. |

## 5. Functional requirements

1. `POST /api/v1/vends` validates the input before any business work begins.
2. PostgreSQL claims a new client reference atomically. Only the winning request calls the operator.
3. The service stores a Reservation journal before remote I/O.
4. Proven success produces a Capture journal and `Succeeded` state.
5. Proven rejection produces a Release journal and `Failed` state.
6. A timeout, malformed response, or unproven server failure produces `ReconciliationRequired`; no capture or release is guessed.
7. `GET /api/v1/vends/{clientReference}` returns the durable result.
8. `GET /api/v1/ledger/vends/{clientReference}` returns the associated entries and balance result.
9. `GET /api/v1/testing/scenarios` describes how to run every local assessment case through normal endpoints.

## 6. Non-functional requirements

- **Correctness:** PostgreSQL is the authority for uniqueness; application process memory is not.
- **Security:** `/api/v1/*` requires `X-API-Key`; health and documentation are readable for local diagnostics.
- **Auditability:** logs contain transaction identifiers, references, state changes, and operator outcome classification without logging raw MSISDN values.
- **Availability:** API replicas can scale horizontally because idempotency is database-backed.
- **Maintainability:** endpoint, application, domain, infrastructure, and presentation responsibilities are separated in one deployable service.

## 7. Delivery plan and timeline

| Stage | Activity | Evidence |
|---|---|---|
| Planning | Confirm request contract, retry behaviour, failure meanings, and accounting rules. | BRD, assumptions, API contract. |
| Build | Implement claim, operator boundary, persistence, journals, and state transitions. | Source code and migrations. |
| Verify | Run unit tests and real PostgreSQL integration tests. | Test report and coverage output. |
| Demonstrate | Start Docker Compose and exercise the browser endpoints. | Swagger UI, scenario catalogue, ledger inspection. |
| Release readiness | Align the adapter with the official operator scaffold and obtain operational approval. | Contract tests and release checklist. |

## 8. Expected outputs and acceptance evidence

The expected deliverables are a running Docker stack, an API contract, a human-readable scenario guide, automated test evidence, and ledger records that can be inspected without database tooling.

The acceptance evidence is:

- one successful request creates a Vend, an operator attempt, Reservation, and Capture;
- a replay returns the original result without a second operator call;
- ten concurrent copies produce one operator side effect;
- a changed duplicate returns `409`;
- every stored journal balances, and PostgreSQL rejects a forced imbalance;
- an unknown operator result remains explicitly available for later reconciliation.

## 9. Operational expectations

Support starts an investigation with the client reference. The vend endpoint shows state; the ledger endpoint shows accounting evidence; structured logs link the reference, transaction ID, correlation ID, and classified operator outcome. No one should decide that a transaction failed merely because it is old.

## 10. Future expectations

The next product phase should add the following in this order:

1. Contract-test the official operator and define how an authoritative status or settlement result is obtained.
2. Build a reconciliation worker that resolves `Pending` and `ReconciliationRequired` using evidence, not a resend.
3. Add funded, agent-specific wallets with opening/funding journals and concurrency-safe available-balance reservation.
4. Add commission, fee, and settlement posting types as immutable journals.
5. Introduce agent identity and authorization before exposing agent-level balances or statements.
6. Add metrics, alerting, secrets management, and deployment automation.

The current aggregate control accounts are suitable for demonstrating the required accounting movements. They are not a complete wallet product and should not be represented as one.

## 11. Risks and dependencies

| Risk or dependency | Approach |
|---|---|
| Official operator contract differs from the simulator | Keep the adapter isolated and contract-test it before release. |
| Remote result is lost after dispatch | Preserve the attempt and reservation; reconcile later. |
| Client retries aggressively | Use durable unique claim, not a cache or in-process lock. |
| Reviewer cannot inspect database state | Expose read-only vend, scenario, and ledger endpoints. |
| Future wallet changes create accounting ambiguity | Add explicit accounts and journal types before adding product behaviour. |
