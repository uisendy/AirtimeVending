# Architecture

This document describes the production shape of the service. The business purpose, delivery plan and future roadmap are in the [Business Requirements Document](BRD.md).

## Design in brief

The application is a small HTTP service backed by PostgreSQL. It receives a vend request from an agent application, records the financial position before it calls the operator, and keeps enough evidence to resolve an uncertain result later.

```text
Agent application / Swagger / REST client
                 |
                 v
          Airtime Vending API
          |        |        |
          |        |        +-- structured application logs
          |        +----------- PostgreSQL
          +-------------------- operator adaptor (HTTP)
```

The service can run as more than one stateless API instance. PostgreSQL is the authority for client-reference uniqueness, so duplicate prevention does not depend on process memory.

## Code organisation

The project uses feature folders for the HTTP use cases and keeps the main business concepts separate from transport and database code.

- `Features/Vends` owns creation and retrieval of vends.
- `Features/Ledger` provides the read-only ledger verification view.
- `Features/Diagnostics` exposes the assessment scenario catalogue.
- `Domain` contains vend, operator-attempt and ledger state.
- `Application` contains shared outcomes and the operator contract.
- `Infrastructure` contains PostgreSQL and operator HTTP implementations.
- `Presentation` contains API-key authentication, correlation and error handling.

Keeping this as one deployable project is deliberate: the exercise has one bounded capability. The folder boundaries are also sensible extraction points if the product later becomes larger.

## Vend lifecycle

The application does not keep a database transaction open while it waits for the operator.

1. A request is validated and the service tries to claim its `clientReference` using PostgreSQL.
2. The winning request stores a `Pending` vend, a reservation journal and a started operator attempt in one local transaction.
3. It makes one operator call. Automatic retries are disabled because a timeout may mean the operator already completed the vend.
4. A second local transaction records the proven result:
   - success captures the reservation;
   - a definite operator rejection releases it;
   - an uncertain outcome remains marked for reconciliation and keeps the reservation.

An exact retry finds and returns the existing vend. The same reference with different business values is rejected with `409 Conflict`; it never creates a second vend.

## Ledger model

Amounts are `long` integer minor units throughout the service. Every reservation, capture and release is represented by a journal with matching debit and credit entries. PostgreSQL has a deferred constraint trigger that rejects an unbalanced journal at commit time.

The `GET /api/v1/ledger/vends/{clientReference}` endpoint is intentionally read-only. It gives reviewers and support staff a direct way to see the journals, entries and balance check for a vend.

## Handling an uncertain operator result

There is no distributed transaction across PostgreSQL and the operator. A process can fail after the operator accepts a vend but before this service saves the final state. The application therefore stores an operator attempt before dispatch and preserves `ReconciliationRequired` as a durable state rather than guessing.

A future reconciliation worker can query the operator using the recorded reference, write the confirmed terminal result and post the appropriate follow-up journal. That worker is not part of this take-home delivery; the route for adding it is defined in the [BRD](BRD.md).

## Security and operations

All business and diagnostic API routes require `X-API-Key`. Only health checks and the Swagger user interface are public so that a reviewer can open the API documentation before supplying the test key. Production deployments should store the key in a secret store, use HTTPS, and send structured logs to a central log platform.
