# Extension Roadmap

The current service deliberately implements a focused, financially safe vending core. It can be extended without replacing that core if new capabilities preserve the existing durable client reference, explicit operator attempt, ledger journal, and reconciliation states.

## Immediate production hardening

1. Replace the development API key with a secret manager or API gateway and rotate keys.
2. Contract-test `OperatorClient` against the official operator implementation.
3. Add metrics and alerts for operator latency, duplicate rate, reconciliation age, failed migrations, and ledger-trigger violations.
4. Run migrations through a separately privileged deployment step rather than the application identity.

## Product capabilities

| Capability | Safe extension approach |
|---|---|
| Funded agent wallets | Add agent and wallet accounts, funding journals, available-balance checks, and a concurrency-safe reservation rule before creating a vend. |
| Fees and commissions | Add immutable, balanced journal lines and explicit posting types; never mutate historical entries. |
| Multiple networks/operators | Route through operator-specific adapters that implement `IOperatorClient`; each adapter needs its own contract tests and idempotency semantics. |
| Reconciliation worker | Read only `Pending` and `ReconciliationRequired` items, obtain authoritative operator/settlement evidence, then post an auditable capture or release resolution journal. Never blindly resend a vend. |
| Notifications/webhooks | Publish an outbox record in the same local transaction as terminal-state changes, then deliver asynchronously with retry and deduplication. |
| Reporting | Build read models from immutable journals and vend state; keep reporting queries away from the write transaction path. |

## Scaling boundaries

PostgreSQL remains the idempotency authority because its unique `client_reference` constraint works across processes and restarts. Redis can later reduce duplicate traffic or cache reads, but it must not decide whether a vend may be sent to an operator.

The application may be replicated horizontally. The database claim is short-lived, and no database transaction is held during the network call to the operator. Scaling does not remove the distributed transaction gap; reconciliation remains the correct treatment for uncertain remote outcomes.

## Changes that require deliberate design

- Currency conversion, partial fulfillment, refunds, chargebacks, and asynchronous operator callbacks all need additional posting types and explicit state transitions.
- Per-agent authorization requires a tenant/agent identity model and ownership checks on every vend/read operation.
- Any retry must be proven safe by the specific operator contract. A generic retry around a money-moving request is unsafe.
