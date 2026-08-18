# Idempotency Design

## Requirement

The caller may retry aggressively, including ten identical requests in the same second. The same logical `clientReference` must never cause more than one operator vend.

The design separates two concerns:

1. **HTTP/request repetition** - several requests may represent the same business intent.
2. **External side-effect ownership** - exactly one local request is allowed to call the operator for that intent.

## Durable invariant

```sql
UNIQUE (client_reference)
```

`clientReference` is the supplied business idempotency identifier and is stored permanently with the vend. PostgreSQL is the final concurrency authority because every API replica shares it and the decision survives process/container restarts.

## Claim algorithm

The implementation does not use `SELECT`-then-`INSERT` as its correctness mechanism and does not use a unique-constraint exception as expected control flow. It executes an atomic PostgreSQL claim:

```sql
INSERT INTO vends (...)
VALUES (...)
ON CONFLICT (client_reference) DO NOTHING;
```

Conceptually:

```text
Request(clientReference, payload)
          |
          v
BEGIN short DB transaction
          |
          v
INSERT ... ON CONFLICT DO NOTHING
          |
      +---+----------------+
      |                    |
 inserted=1             inserted=0
 NEW OWNER               DUPLICATE
      |                    |
      |                    +--> rollback empty claim tx
      |                         reload existing Vend
      |                         compare payload
      |                            | same      | different
      |                            v           v
      |                         replay      409 Conflict
      |
      +--> insert Reservation journal
      +--> insert OperatorAttempt(Started)
      +--> COMMIT
              |
              v
       call operator ONCE
```

PostgreSQL serializes concurrent contenders for the same unique value. Only the request whose `INSERT` succeeds receives `VendClaim.IsOwner=true`; only that request may cross the external side-effect boundary.

## Same key, same request

A replay must match the persisted business identity:

- MSISDN;
- network value;
- amount in integer minor units.

The comparison is exact as supplied. The brief does not define network aliases, MSISDN normalization, or casing rules, so the implementation intentionally does not invent them.

Same reference + same persisted payload returns the current existing Vend state and **never calls the operator again**.

## Same key, different request

If the same `clientReference` arrives with a different MSISDN, network, or amount, the API returns `409 Conflict`.

This prevents a caller from accidentally/maliciously changing the financial intent behind an already-used business identifier.

## Why not `lock` / `SemaphoreSlim`

They synchronize threads inside one process only:

```text
API replica A lock != API replica B lock
```

They also disappear on restart. They can implement local single-flight optimization, but they cannot be the durable financial authority in a horizontally scaled service.

## Why Redis is not required in this submission

Redis can be useful, but the exercise requires correctness for a small, explicit concurrency case and asks candidates to prioritize focused correctness over breadth.

A plain Redis `GET` before PostgreSQL does **not** suppress the first simultaneous burst: ten brand-new concurrent requests can all see a cache miss and still reach PostgreSQL. Redis becomes materially useful when used as a fast atomic admission layer (`SET ... NX`) or for completed-response replay.

A larger-system flow could be:

```text
Request
  |
  v
Redis fast path / SET NX
  | cache hit or processing -> short-circuit
  | new candidate
  v
PostgreSQL durable claim
  | inserted -> owner
  | conflict -> existing transaction
  v
Operator
```

Even then, **Redis miss/lease ownership must never be proof that a financial operation is new**. Redis may be restarted, evicted, expire a key, or fail over. PostgreSQL remains the source of truth.

### Why this matters

- Redis = duplicate suppression / performance / response cache.
- PostgreSQL unique business key = durable ownership/correctness.

If Redis is unavailable in the larger design, the service can fall back to the PostgreSQL path without changing correctness; only duplicate-storm performance degrades.

## Why not generic `Idempotency-Key` middleware now

A generic platform idempotency subsystem often stores `(scope, operation, idempotency_key)`, request fingerprint, result status/body and expiration. That is valuable when one API exposes many money-moving commands.

This exercise already supplies a durable business identifier: `clientReference`. Adding a second key would create two identities without solving an additional stated requirement.

For a larger platform, a reusable idempotency record can be added in front of the Vend invariant while preserving `UNIQUE(client_reference)` inside the vending domain.

## Why not SERIALIZABLE for every vend

Serializable isolation is broader than the invariant being protected and introduces serialization-failure/retry handling. A unique index plus a short transaction is a more targeted primitive for one unique business key.

## Why not PostgreSQL advisory locks

Advisory locks can coordinate a hashed reference, but they introduce lock-key derivation/collision/lifecycle concerns and still need a durable uniqueness invariant. They are unnecessary here.

## No idempotency TTL

A financial `clientReference` is not reused merely because a cache duration elapsed. A delayed retry after 24 hours must still resolve to the original transaction. Retention follows financial/audit policy, not cache convenience.

## What the design does not claim

This is **not** a claim of globally exactly-once execution across PostgreSQL and the telecom operator. Those systems do not share one atomic commit. If the operator commits but the local response/finalization is lost, the outcome is uncertain and must be reconciled rather than blindly retried.

The invariant is deliberately narrower and defensible:

> One durable client reference elects one local owner of the operator side effect; uncertain external outcomes remain explicit and recoverable.
