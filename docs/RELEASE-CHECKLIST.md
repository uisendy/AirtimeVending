# Release Checklist

## Code and review

- [ ] Scope matches approved change/ticket.
- [ ] High-risk financial/idempotency changes received explicit review.
- [ ] ADR updated for material architecture decisions.
- [ ] `CHANGELOG.md` updated.

## Quality

- [ ] `dotnet format --verify-no-changes` passes.
- [ ] Release build passes with warnings as errors.
- [ ] Unit/integration tests pass.
- [ ] Concurrent duplicate test passes against real PostgreSQL.
- [ ] Coverage report reviewed for changed critical paths.
- [ ] NuGet vulnerability scan reviewed.
- [ ] No committed secrets/local environment files.

## Database

- [ ] Migration reviewed and tested from previous schema.
- [ ] Unique/check/ledger constraints preserved.
- [ ] Backup/recovery point considered for production change.
- [ ] Rollback/forward-fix compatibility documented.

## Security

- [ ] Production secrets come from approved secret management.
- [ ] TLS/network policy confirmed.
- [ ] Logs reviewed for credentials/customer data.
- [ ] Container/dependency scan completed in production pipeline.

## Deployment

- [ ] Artifact built from approved commit/tag and digest recorded.
- [ ] Environment configuration validated.
- [ ] Health/readiness checks pass.
- [ ] Post-deploy transaction/idempotency smoke check completed in an approved environment.
- [ ] Monitoring shows no unexpected increase in Pending/ReconciliationRequired transactions.

## Evidence

- [ ] Test/coverage results retained.
- [ ] Migration/release logs retained.
- [ ] Approvals and artifact version/digest retained.
