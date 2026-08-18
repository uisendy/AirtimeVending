# Contributing

## Principles

Changes must preserve the core financial invariants before optimizing convenience or throughput.

1. Never introduce floating-point types for money.
2. Never weaken `client_reference` uniqueness or allow more than one owner to call the operator.
3. Never automatically retry an outcome that may have committed externally.
4. Every movement of value must be represented by a balanced journal.
5. Expected business outcomes use `Result`; unexpected faults are handled centrally.
6. Validation is performed before business processing and does not contain hidden database side effects.
7. Endpoints stay thin; domain/infrastructure responsibilities remain separated.

## Local workflow

```bash
dotnet tool restore
dotnet restore AirtimeVending.slnx
dotnet format AirtimeVending.slnx
dotnet build AirtimeVending.slnx -c Release
dotnet test AirtimeVending.slnx -c Release
```

Before review, run `./scripts/verify.sh` or `./scripts/verify.ps1`.

## Pull-request expectations

Even if this take-home is submitted as a single repository snapshot, normal team governance would require:

- a clear change description and risk assessment;
- tests for changed financial/concurrency behavior;
- no committed secrets;
- database migration review for schema changes;
- security review when authentication, external calls, or sensitive logging changes;
- documentation/ADR updates when a material architecture decision changes;
- successful quality gate and dependency vulnerability check.

## Commit guidance

Prefer small, reviewable commits with imperative messages, for example:

```text
feat: enforce database-backed vend idempotency
test: prove concurrent duplicates call operator once
docs: record indeterminate-outcome decision
```

## Architecture changes

A material change to idempotency, ledger semantics, operator outcome classification, persistence boundaries, or authentication must include a new or superseding ADR in `docs/adr/`.
