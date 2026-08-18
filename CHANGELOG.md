# Changelog

All notable changes to this project are documented here. The format follows Keep a Changelog concepts and semantic versioning intent.

## [0.2.0] - 2026-08-16

### Changed
- Moved structural validation into a reusable Minimal API endpoint filter so feature endpoints remain thin.
- Reworked idempotency claim to PostgreSQL `INSERT ... ON CONFLICT DO NOTHING`, avoiding expected unique-conflict exceptions as control flow.

### Added
- 100-request idempotency stress proof and reconciliation replay coverage.
- Requirements traceability, case-study, assumptions and scaling-evolution documents.
- ADR documenting why Redis is a future optimization rather than a submission dependency.

## [0.1.0] - 2026-08-15

### Added

- ASP.NET Core/.NET 10 vertical-slice service.
- PostgreSQL-backed durable idempotency on `client_reference`.
- Explicit same-reference/different-payload conflict handling.
- Double-entry reservation, capture, and release journals using integer minor units.
- Explicit `Pending`, `Succeeded`, `Failed`, and `ReconciliationRequired` states.
- Operator outcome classification with no blind retry on uncertain money movement.
- Shared API-key middleware with constant-time comparison.
- Correlation identifiers, JSON logging, liveness and readiness endpoints.
- Docker Compose and development-only deterministic operator simulator.
- PostgreSQL Testcontainers integration tests, including ten concurrent duplicate requests.
- Formatting, analyzer, vulnerability-check and coverage governance.
- Architecture, security, deployment, operations, testing, governance and ADR documentation.
