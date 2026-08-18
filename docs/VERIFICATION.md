# Verification

The repository quality gate was run after the reviewer-facing API and documentation were added.

- Release build: passed with no warnings or errors.
- Automated tests: 28 passed, 0 failed.
- Formatting: passed.
- Dependency vulnerability check: no known vulnerable packages.
- Docker Compose configuration: validated.

The integration tests start an isolated PostgreSQL container through Testcontainers. They cover the duplicate claim, concurrent requests, ledger constraint, authentication, the Swagger document, the scenario catalogue and ledger verification endpoint.

Run the same checks locally:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1
```

The command requires a running Docker engine for the PostgreSQL-backed tests. A missing `.git` directory only skips the Git-tracked secret scan; it does not skip build or test checks.

For a running-stack walk-through, use the [Examiner Guide](EXAMINER-GUIDE.md) or the [Acceptance Test Plan](ACCEPTANCE-TEST-PLAN.md).
