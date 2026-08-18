# Examiner Guide

This is the shortest route through the running application. It uses the browser API instead of requiring a script.

## 1. Start the stack

```powershell
docker compose up --build
```

Wait for the API message that it is listening on port 8080, then choose either `http://localhost:8080/swagger` or `http://localhost:8080/scalar`. Both use the same API definition and can send requests.

## 2. Authorize once

Select the API-key authorization control and enter:

```text
local-development-api-key
```

All business endpoints now include `X-API-Key` automatically. Health checks remain usable without it.

## 3. Open the scenario catalogue

Run `GET /api/v1/testing/scenarios`. The response gives a request body and expected response for success, duplicate replay, conflict, validation, explicit rejection, timeout, malformed response, server failure, and concurrency.

## 4. Run a scenario

Copy one request from the catalogue into `POST /api/v1/vends` and execute it. Use a new `clientReference` if a prior browser session has already used the example value.

Then inspect both:

```text
GET /api/v1/vends/{clientReference}
GET /api/v1/ledger/vends/{clientReference}
```

The first shows the business state. The second shows the evidence: journals, account codes, debit totals, credit totals, and the calculated balance result.

## 5. Verify the important edge cases

| Case | Browser action | Expected result |
|---|---|---|
| Exact duplicate | Submit the same request twice. | First `201`; second `200` with `replayed: true`. |
| Changed duplicate | Reuse the reference but change `amountMinor`. | `409 Conflict`; the original request is untouched. |
| Operator rejection | Use an MSISDN ending `1111`. | `Failed`; Reservation and Release journals. |
| Unknown outcome | Use an MSISDN ending `2222`, `3333`, or `4444`. | `ReconciliationRequired`; Reservation remains. |
| Ledger evidence | Open the ledger route after any result. | Each journal has equal debit and credit totals. |

For the ten-request concurrency case, send the same JSON body ten times at once with a REST client or run the optional [Acceptance Test Plan](ACCEPTANCE-TEST-PLAN.md). The application purposely has no endpoint that fabricates concurrent financial requests; the normal vend endpoint is the behaviour under test.

## What the browser guide does not claim

The local simulator is a stand-in, not the absent official operator scaffold. The rest of the service can be inspected and tested locally, but final operator wire compatibility requires that supplied contract.
