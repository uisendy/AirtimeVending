# API Documentation

## Interactive documentation

With Docker Compose running, use either interactive API reference:

- Swagger: `http://localhost:8080/swagger`
- Scalar: `http://localhost:8080/scalar`

Both views use the same OpenAPI document. In either interface, select the API-key authorization control and enter the development key:

```text
local-development-api-key
```

The key is sent as `X-API-Key` on protected routes. Health and documentation routes are public so a reviewer can open them before authorizing; every `/api/v1/*` request still requires the key.

## Endpoints

| Method | Route | Use |
|---|---|---|
| `GET` | `/health/live` | Confirms the API process is running. |
| `GET` | `/health/ready` | Confirms the API can reach PostgreSQL. |
| `GET` | `/api/v1/testing/scenarios` | Lists every browser-testable exercise scenario and payload. |
| `POST` | `/api/v1/vends` | Creates a vend or returns a prior result for a duplicate request. |
| `GET` | `/api/v1/vends/{clientReference}` | Reads the durable vend state. |
| `GET` | `/api/v1/ledger/vends/{clientReference}` | Shows journals, entry lines, and debit/credit verification for one vend. |

## Create or replay a vend

`POST /api/v1/vends`

```json
{
  "clientReference": "EXAM-SUCCESS-001",
  "msisdn": "08031234567",
  "network": "MTN",
  "amountMinor": 100000
}
```

`amountMinor` is a positive integer. For Nigerian naira, `100000` represents ₦1,000.00 when the minor unit is kobo.

| Status | Meaning |
|---|---|
| `201 Created` | A new request reached a known terminal result. |
| `200 OK` | Exact replay of a known terminal transaction. |
| `202 Accepted` | The transaction is pending or requires reconciliation. |
| `400 Bad Request` | The request is structurally invalid. |
| `401 Unauthorized` | The API key is missing or wrong. |
| `409 Conflict` | The client reference belongs to a request with different business fields. |

## Local test scenarios

`GET /api/v1/testing/scenarios` is the source of truth for local test inputs. It documents the simulator's suffixes and expected results without creating data. Send a listed request body to the normal vend endpoint, then call:

```text
GET /api/v1/vends/{clientReference}
GET /api/v1/ledger/vends/{clientReference}
```

The ledger response shows each journal's debit total, credit total, balance result, account code, and individual lines. A successful vend has Reservation and Capture journals. A definite rejection has Reservation and Release. An uncertain result retains Reservation only.

## Concurrency

Swagger and Scalar are suited to individual requests. To prove concurrent idempotency, use a REST client or the optional helper to send the exact same request body ten times at once. All calls must use the same `clientReference`; one returns `201`, and the other callers return `200` or `202` depending on the persisted state when they read it.

Confirm one vend and balanced journals with the ledger endpoint. The automated PostgreSQL integration test also verifies exactly one operator call.

## Production note

The suffix-driven outcomes are only for the local simulator. The official operator contract must define which HTTP statuses and payloads prove success, rejection, or uncertainty. Adapt the operator client and its contract tests to that contract; do not make a timeout look like a failure just to simplify a response.
