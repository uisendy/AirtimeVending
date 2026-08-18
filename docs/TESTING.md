# Testing Strategy

## Goal

Testing is risk-weighted. The exercise explicitly values targeted proof on dangerous behavior over exhaustive tests of trivial code.

## Test layers

### Domain unit tests

Fast tests verify state and ledger construction:

- a journal transfer has equal debit and credit;
- non-positive money is rejected;
- a Vend has an explicit state and does not permit arbitrary repeated terminal transitions.

### Validation tests

FluentValidation tests prove structural invalid input is rejected before business processing.

### PostgreSQL integration tests

Idempotency correctness depends on real database concurrency/unique constraints, so these tests use **PostgreSQL Testcontainers**, not EF InMemory. The production claim uses `INSERT ... ON CONFLICT DO NOTHING`, so the test exercises the same provider behavior that elects the durable owner.

`VendIntegrationTests` covers the most important matrix:

| Test | Expected proof |
|---|---|
| 10 simultaneous same ref/payload | required proof: 1 Vend, 1 operator call, 1 attempt, 1 Reservation, 1 Capture |
| 100 simultaneous same ref/payload | stress proof: still exactly 1 operator side effect |
| same ref/payload sequential replay | second request is replay; no second operator call |
| same ref/different amount | 409; no second operator call/row |
| indeterminate outcome | 202 + `ReconciliationRequired`; Reservation only |
| definite failure | `Failed`; Reservation + Release |
| journal checks | debit total equals credit total for each journal |

The operator is replaced by a deterministic counting test double because the purpose of these tests is to prove **our database/application concurrency boundary**. PostgreSQL remains real because substituting it would invalidate the key concurrency proof.

### Docker acceptance tests

`scripts/acceptance.ps1` drives the running Compose deployment over HTTP using unique development references. It covers API-key rejection, validation, success, replay, conflict, each local operator outcome, and ten concurrent duplicate requests. `-VerifyDatabase` adds read-only PostgreSQL assertions for one durable concurrent vend and balanced journals.

This is deliberately separate from the xUnit integration tests. The xUnit test double can count external calls exactly; the Docker acceptance run proves container wiring, migrations, HTTP middleware and the operator adapter together. See [Docker Acceptance Test Plan](ACCEPTANCE-TEST-PLAN.md).

## Why not EF Core InMemory for idempotency

The InMemory provider does not faithfully reproduce PostgreSQL unique constraints, transactions, SQL isolation or `ON CONFLICT` ownership semantics. A concurrency test against it could pass while production duplicates money.

## Coverage policy

Coverage is collected with Coverlet. There is deliberately no arbitrary build-breaking global percentage in this take-home because a high percentage can be gamed with low-value tests. Review the report with these expectations:

- idempotency owner/loser/conflict branches: near-complete;
- operator success/definite/indeterminate branches: near-complete;
- ledger posting paths and balance invariant: complete for implemented lifecycle;
- domain state transitions: high;
- framework wiring/migration code: lower priority.

A mature team may enforce thresholds after establishing a stable baseline, for example >=80% line/branch at the application/domain boundary while retaining explicit critical-path tests as non-negotiable gates.

## Commands

```bash
dotnet test AirtimeVending.slnx -c Release
```

Coverage:

```bash
dotnet test AirtimeVending.slnx \
  -c Release \
  --settings coverlet.runsettings \
  --collect:"XPlat Code Coverage"
```

Docker/API acceptance:

```powershell
.\scripts\acceptance.ps1 -VerifyDatabase
```

## Additional tests for a larger implementation

- process termination after durable claim but before HTTP dispatch;
- process termination after operator response but before finalization commit;
- concurrent reconciliation vs live finalization;
- duplicate settlement-file ingestion;
- database connection loss before/after claim commit;
- operator contract tests for each exact scaffold failure shape;
- amount boundaries and database overflow controls;
- load tests measuring contention on hot references versus normal distinct references.
