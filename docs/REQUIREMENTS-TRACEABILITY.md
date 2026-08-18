# Requirements Traceability Matrix

This matrix shows where each assessment requirement is implemented and how it is proven.

| Requirement | Implementation | Primary proof/test | Notes |
|---|---|---|---|
| POST vend accepts client reference, MSISDN, network, amount | `Features/Vends/CreateVend` | `VendIntegrationTests` | Request uses integer `AmountMinor`. |
| Repeated same reference is safe | PostgreSQL `UNIQUE(client_reference)` + `ClaimAsync` | `Sequential_same_reference...` | Replay never calls operator again. |
| Ten concurrent identical requests cannot double-vend | `INSERT ... ON CONFLICT DO NOTHING` durable owner election | `Ten_concurrent_identical_requests_produce_exactly_one_operator_vend` | Test uses real PostgreSQL via Testcontainers. |
| Same reference + different request is different | `Vend.Matches` + conflict Result | `Same_reference_with_different_amount...`, canonical identity theory, conflict race test | Returns HTTP 409. |
| Every movement is double entry | `LedgerJournal.Transfer` + journal/entry schema | `LedgerJournalTests`, `LedgerDatabaseInvariantTests` | Deferred DB trigger independently rejects unbalanced journals. |
| Integer minor units only | `long AmountMinor` throughout domain/schema | source guard in `scripts/verify.*` | Guard fails if `float`, `double` or `decimal` appears in application C# source. |
| In-flight/success/failure explicit | `VendStatus` | `VendTests`, integration tests | Includes `ReconciliationRequired` for uncertainty. |
| Distinct operator failures handled explicitly | `OperatorOutcome`, `OperatorClient`, finalization switch | operator/failure integration tests | Exact wire mappings must be aligned to official scaffold. |
| Timeout after remote commit must not be guessed | `Indeterminate -> ReconciliationRequired` | `Indeterminate_operator_outcome...` | Reservation remains in suspense; no retry. |
| No stranded transaction without path forward | `Pending`/`ReconciliationRequired`, attempt evidence, reconciliation design | `RECONCILIATION-DESIGN.md`, `OPERATIONS.md` | Worker intentionally not implemented. |
| Single `docker compose up` | `compose.yaml`, `Dockerfile` | health checks + `scripts/acceptance.ps1` | Development simulator is only because official scaffold was unavailable. |
| Shared API key only | `ApiKeyMiddleware` | `Missing_api_key...` | Constant-time comparison; no user-management scope added. |
| Targeted tests, especially concurrency | xUnit + real PostgreSQL Testcontainers | `VendIntegrationTests`, `IdempotencyStressTests` | Includes required 10-request proof plus 100-request stress case. |
| Deployed API demonstration | `scripts/acceptance.ps1` | Docker Acceptance Test Plan | Covers HTTP, container and migration wiring without deleting development data. |
| Logs sufficient for transaction investigation | structured JSON logs + correlation ID | `OPERATIONS.md` | Logs Vend ID, client reference, status/outcome; avoids raw MSISDN. |
| README: run/test instructions | `README.md` | documentation review | Included. |
| README: failure modes and handling | `README.md`, `OPERATOR-CONTRACT.md` | documentation review | Included with explicit uncertainty handling. |
| README: deliberate omissions | `README.md` | documentation review | Included. |
| README: two-more-weeks priority | `README.md` | documentation review | Included. |
| README: AI disclosure and rejected output | `README.md` | documentation review | Included. |
| README: submission weaknesses | `README.md` | documentation review | Included. |
