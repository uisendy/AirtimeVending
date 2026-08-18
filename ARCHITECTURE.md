# Architecture Guide

This guide explains how the Airtime Vending Service works without assuming that the reader already knows the codebase. It complements the detailed business requirements in [docs/BRD.md](docs/BRD.md) and the practical test steps in [docs/EXAMINER-GUIDE.md](docs/EXAMINER-GUIDE.md).

## The problem the service solves

An agent application asks the service to sell airtime to a mobile number. Mobile networks are unreliable, so the agent may send the same instruction many times. The service must make sure that one business request produces at most one operator call and one financial record.

The request has four important values:

- a `clientReference`, supplied by the agent and used as the durable idempotency key;
- an MSISDN, the customer phone number;
- a network; and
- an amount in integer minor units.

## Main building blocks

```text
Agent application, Swagger, or Scalar
                 |
                 v
          Airtime Vending API
          |        |        |
          |        |        +-- structured logs
          |        +----------- PostgreSQL database
          +-------------------- operator HTTP adaptor
```

The API is stateless. PostgreSQL holds the durable transaction, attempt, and ledger records. This means multiple API instances can run safely because they all use the same database rule when deciding whether a request is new.

## What happens when a vend arrives

1. The API checks the request and the `X-API-Key`.
2. PostgreSQL tries to claim the `clientReference`. A unique database constraint means only one identical concurrent request can win.
3. The winning request stores a `Pending` vend, a reservation journal, and a started operator attempt before making a remote call.
4. The API calls the operator once.
5. It stores the proven result:
   - success becomes `Succeeded` and captures the reservation;
   - a definite rejection becomes `Failed` and releases the reservation;
   - a timeout, malformed response, or unproven server error becomes `ReconciliationRequired`.

If an agent repeats the exact same request, the API returns the saved transaction instead of vending again. If it reuses the reference with a different amount, network, or phone number, the API returns `409 Conflict`. That protects the customer from a reference being accidentally reused for different value.

## Why uncertain results are kept open

The local database and a telecom operator cannot commit one shared transaction. An operator could complete the airtime sale just before a timeout reaches this service. Calling the operator again would risk selling airtime twice; marking it failed would make the ledger inaccurate.

For that reason, `ReconciliationRequired` is a deliberate state, not an error that has been forgotten. The existing reservation remains visible until a future reconciliation worker obtains authoritative operator or settlement evidence and posts a capture or release.

## The ledger in simple terms

Every movement has two entries: one debit and one credit with the same amount. Amounts are stored as `long` integer minor units, never as floating-point values. PostgreSQL independently rejects an unbalanced journal when the transaction commits.

The API exposes `GET /api/v1/ledger/vends/{clientReference}` so an examiner or support colleague can inspect the journals, line items, totals, and balance result without querying the database directly.

## Where to look in the code

| Area | Responsibility |
|---|---|
| `Features` | HTTP endpoints and the vend use cases. |
| `Domain` | Transaction statuses, operator attempts, and ledger concepts. |
| `Infrastructure` | PostgreSQL persistence, migrations, and the operator HTTP client. |
| `Presentation` | Authentication, correlation IDs, validation, and error handling. |
| `tests` | Unit and real-PostgreSQL integration tests. |

## Running and inspecting the service

Run `docker compose up --build`, then open either `http://localhost:8080/swagger` or `http://localhost:8080/scalar`. Use `local-development-api-key` in the API-key authorization control. The scenario endpoint, vend endpoints, and ledger endpoint are documented in [docs/API.md](docs/API.md).

The suffix-based operator results are only for the development simulator. A production integration must contract-test the operator adaptor against the real operator's published contract.
