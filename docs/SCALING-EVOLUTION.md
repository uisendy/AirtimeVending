# Scaling Evolution (Discussion Only - Not Required by the Exercise)

The submission stays deliberately small. This document records how the same correctness model can evolve if throughput or product scope grows.

## Redis fast-path idempotency

Redis is not required for the stated ten-request concurrency test. If duplicate storms become operationally significant, add Redis as an optimization:

1. validate request;
2. optionally replay a completed Redis result;
3. atomically `SET NX` a short-lived processing marker to suppress duplicate contenders;
4. **still** attempt PostgreSQL durable ownership before any operator call;
5. persist final database state;
6. refresh Redis with the terminal/current response.

Rules:

- Redis hit may short-circuit work.
- Redis miss never proves the vend is new.
- Redis outage falls back to PostgreSQL; correctness is unchanged.
- PostgreSQL remains the source of truth.

A simple Redis `GET` alone does not suppress the first brand-new concurrent burst because all contenders can observe a miss before any result is cached.

## Concurrent balance reservation

Do not implement until product requirements define funded agent wallets/balances. Idempotency solves repeated **same transaction**; balance reservation solves simultaneous **different transactions** spending one account.

A future design would use an atomic database update/row-level invariant such as:

```sql
UPDATE accounts
SET available_minor = available_minor - @amount
WHERE id = @accountId
  AND available_minor >= @amount;
```

Rows affected becomes the atomic reservation decision. This is intentionally absent from the take-home because the brief does not define wallet balance semantics.

## Outbox/inbox and messaging

If notifications, analytics, settlement or downstream services become asynchronous, introduce a transactional outbox so financial state and event intent commit together. Consumers should use inbox/message-id idempotency because message delivery is normally at-least-once.

## Multiple operators

Introduce an operator router/strategy behind the existing `IOperatorClient` seam. Do not spread `if (network == ...)` branches throughout business handlers.

## Generic platform idempotency

If many commands exist, introduce a durable platform table keyed by `(scope, operation, idempotency_key)` with request fingerprint and replay metadata, while preserving domain-level unique business references.

## Database growth

Prefer measured progression: indexes/query tuning -> pooling -> partitioning/archival -> replicas for appropriate reads -> sharding only when demonstrated necessary. Financial reconciliation becomes harder when data is prematurely distributed.
