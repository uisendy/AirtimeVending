# Airtime Vending Service

This repository contains a small ASP.NET Core service for selling airtime. It was built for a take-home exercise where the important question is not just whether a request can be sent to an operator, but whether it stays safe when mobile clients retry, requests arrive together, or an operator response is uncertain.

The service accepts a client reference, MSISDN, network, and integer minor-unit amount. PostgreSQL owns the idempotency decision; a second copy of the same request does not create a second vend.

## What is implemented

- A vend API with a shared `X-API-Key`.
- Durable duplicate handling using a PostgreSQL unique constraint on `client_reference`.
- Explicit `Pending`, `Succeeded`, `Failed`, and `ReconciliationRequired` transaction states.
- A balanced journal for reservation, capture, and release movements.
- A database constraint trigger that rejects an unbalanced journal even if application code is bypassed.
- A Docker Compose setup with PostgreSQL and a deterministic development operator simulator.
- Swagger UI, a browser-readable scenario catalogue, and a ledger inspection endpoint for reviewers.

## Start the service

Docker is the simplest option:

```powershell
docker compose up --build
```

When the API reports that it is listening on port 8080, open:

- Swagger UI: `http://localhost:8080/swagger`
- Scalar API reference: `http://localhost:8080/scalar`
- Live check: `http://localhost:8080/health/live`
- Readiness check: `http://localhost:8080/health/ready`

The local development API key is:

```text
local-development-api-key
```

Choose either Swagger or Scalar, select the API-key authorization control, enter that value, and then test the protected endpoints. Both documentation pages are public so they can load in a browser; every `/api/v1/*` request still requires the key.

## Test the assessment scenarios in the browser

Start with `GET /api/v1/testing/scenarios` in Swagger. It returns the inputs and expected result for every local scenario. Send those request bodies to `POST /api/v1/vends`, then use the read endpoints to inspect the outcome:

| Purpose | Endpoint |
|---|---|
| Submit or replay a vend | `POST /api/v1/vends` |
| Check transaction state | `GET /api/v1/vends/{clientReference}` |
| Inspect journals and debit/credit totals | `GET /api/v1/ledger/vends/{clientReference}` |
| View the scenario catalogue | `GET /api/v1/testing/scenarios` |

Use a new reference for every separate experiment. For duplicate handling, repeat exactly the same request. For a conflict, reuse the reference but change the amount, MSISDN, or network; the API returns `409 Conflict` and keeps the original transaction.

The local operator simulator uses MSISDN suffixes only to make testing repeatable:

| Ending | Result |
|---|---|
| Anything else | Successful vend (`201`, `Succeeded`) |
| `1111` | Definite rejection (`201`, `Failed`) |
| `2222` | Timeout after a possible remote commit (`202`, `ReconciliationRequired`) |
| `3333` | Malformed operator response (`202`, `ReconciliationRequired`) |
| `4444` | Operator server failure (`202`, `ReconciliationRequired`) |

The timeout, malformed response, and server-failure cases are deliberately not retried by the service. A retry could produce airtime twice when the operator already committed the first request.

For the ten-request concurrency check, send the same valid payload ten times at once with a REST client or the acceptance helper. Exactly one caller owns the vend; the rest receive the current durable result. The automated test suite proves the operator is called once.

More detailed browser instructions are in [Examiner Guide](docs/EXAMINER-GUIDE.md) and the full contract is in [API Documentation](docs/API.md).

## Run automated checks

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1
```

This verifies formatting, builds the Release configuration, runs the PostgreSQL-backed test suite with coverage, checks dependencies, and validates Compose configuration. The test suite uses its own temporary PostgreSQL container and does not use the development database.

## Important decisions

### Duplicate requests

The client reference is the idempotency key. PostgreSQL stores it with a unique constraint. If the same reference and the same business fields arrive again, the API returns the existing transaction. If the same reference carries a different amount, MSISDN, or network, it is rejected with `409 Conflict`. Treating that request as a replay could apply the wrong value to the wrong recipient.

### Money and ledger entries

Amounts are `long` minor units throughout the domain and database. There are no floating-point balances. Every reservation, capture, and release is a debit/credit journal with equal totals. The ledger endpoint is provided for review; the database trigger is the final protection.

### Uncertain operator outcomes

An operator timeout is not evidence of failure. The service records the attempt and leaves the value reserved in `ReconciliationRequired`. A later process must use authoritative operator or settlement evidence to post either a capture or a release. It must never resend the vend blindly.

## Scope and limitations

The exercise asks for a shared API key, a single operator, and a focused vending core. It does not supply a funded wallet model, agent identity, commissions, settlement files, or a reconciliation worker. The current ledger therefore uses control accounts rather than agent-specific wallet balances.

The official deterministic operator scaffold referenced by the brief is not in this workspace. The development simulator keeps Docker runnable, but the final adapter must be contract-tested against the official scaffold before a production or final exercise submission.

The planned path from this core to a fuller product is described in [Business Requirements Document](docs/BRD.md) and [Extension Roadmap](docs/EXTENSIBILITY.md).

## Documentation

- [Business Requirements Document](docs/BRD.md)
- [Examiner Guide](docs/EXAMINER-GUIDE.md)
- [API Documentation](docs/API.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Verification Results](docs/VERIFICATION.md)
- [Testing Strategy](docs/TESTING.md)
- [Ledger Design](docs/LEDGER.md)
- [Operations Runbook](docs/OPERATIONS.md)
- [Requirements Traceability](docs/REQUIREMENTS-TRACEABILITY.md)
- [Assumptions and Boundaries](docs/ASSUMPTIONS.md)
- [Extension Roadmap](docs/EXTENSIBILITY.md)

## Tooling note

Automation tools were used for routine scaffolding and review. The database constraints, state handling, failure behaviour, and tests were checked against the exercise requirements and reviewed as part of the implementation.
