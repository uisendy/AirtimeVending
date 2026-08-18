# Engineering Governance

## Purpose

This document defines the minimum engineering controls for the Airtime Vending Service. The controls are intentionally lightweight enough for a small service while protecting the areas where failure has financial impact.

## Ownership and change control

In a production team, each change should have one accountable engineer and at least one reviewer. Changes to the following are **high risk** and require explicit review evidence:

- idempotency key semantics or unique constraints;
- transaction/state transitions;
- ledger account/posting rules;
- operator request/response classification;
- secrets/authentication;
- database migrations;
- logging of identifiers/customer data;
- production deployment/rollback procedures.

A material architecture change must add or supersede an ADR under `docs/adr/`.

## Quality gates

A release candidate must pass:

1. `dotnet format --verify-no-changes`.
2. Release build with compiler/analyzer warnings treated as errors.
3. Automated tests, including PostgreSQL concurrency integration tests.
4. Coverage collection and review focused on financial/idempotency branches.
5. NuGet vulnerability scan.
6. Secret review (`git diff`, ignored local files, and an approved secret scanner in a real pipeline).
7. Database migration review.
8. Documentation/release checklist update.

The repository supplies `scripts/verify.sh` and `scripts/verify.ps1` for the portable subset of these controls.

## Coding standard

- `.editorconfig` is authoritative for formatting/style.
- Nullable reference types are enabled.
- Built-in .NET analyzers run at the latest analysis level.
- Warnings are errors except NuGet advisory warnings, which are surfaced independently by the vulnerability gate rather than hidden inside compile behavior.
- Public abstractions should exist only where they enforce a boundary or enable a real substitution (for example `IOperatorClient`).
- Avoid `Common`, `Helpers`, or `Utils` dumping grounds.
- No catch-all `try/catch` in endpoints. Expected outcomes return `Result`; unexpected failures reach the global exception boundary.

## Database governance

- Schema changes require EF Core migrations committed with the code.
- Never edit an already-applied production migration; create a forward migration.
- Financial uniqueness/check constraints and the deferred ledger-balance trigger are treated as code-level contracts.
- Production migration execution should be an explicit release step or controlled startup policy. `Database:AutoMigrate` defaults to false; Docker Compose enables it only for exercise/local operability. See `DEPLOYMENT.md`.
- Back up before destructive migrations and document rollback/data repair procedures.

## Release versioning

Use semantic-versioning intent:

- PATCH: compatible defect/security fix.
- MINOR: compatible behavior/API addition.
- MAJOR: incompatible contract or financial-semantic change.

Update `CHANGELOG.md` for every release.

## Security governance

- Secrets are externalized and rotated.
- Least privilege is required for the database identity.
- The application container runs as non-root.
- Dependency/container scanning and artifact signing belong in production CI/CD, although CI configuration is deliberately outside this exercise scope.
- Security-relevant changes should update `THREAT-MODEL.md`.

## Operational governance

For financial incidents, preserve evidence first: client reference, vend ID, operator attempt, journal rows, correlation ID, and relevant logs. Never resolve an uncertain vend by manually changing timestamps or re-sending the operator request without reconciliation evidence.
