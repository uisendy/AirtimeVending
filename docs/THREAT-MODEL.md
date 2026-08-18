# Threat Model

## Assets

- Money/value represented by the ledger.
- Vend state and client-reference uniqueness.
- Operator credentials/endpoint trust (when the real scaffold/service requires credentials).
- Shared API key.
- PostgreSQL transaction/audit records.
- Customer phone identifiers.

## Trust boundaries

```text
Agent/mobile client
       │ shared API key / HTTPS
       ▼
Airtime Vending API
       │ authenticated DB connection
       ▼
PostgreSQL

Airtime Vending API
       │ operator protocol
       ▼
Telecom Operator
```

## Primary threats and controls

| Threat/failure | Impact | Control |
|---|---|---|
| Concurrent duplicate requests | Multiple customer vends | DB unique `client_reference`; only insert winner owns operator call |
| Same reference altered payload | Reference confusion / wrong value | Canonical field comparison + 409 Conflict |
| Timeout after operator commit | Double vend if retried | `Indeterminate` -> `ReconciliationRequired`; no automatic retry |
| Process crash after external commit | Local/external divergence | Pre-dispatch durable attempt + suspense reservation + future reconciliation path |
| Duplicate ledger posting | Incorrect books | Unique `(vend_id, posting_type)` + transaction boundary |
| Floating-point rounding | Financial drift | `long`/`bigint` minor units only |
| Unauthorized API use | Fraudulent vends | Shared API key, constant-time comparison, TLS requirement |
| Credential leakage in repository/image | Service/database compromise | ignored local secrets, runtime injection, multi-stage image |
| Sensitive logging | Privacy/credential exposure | no API key/raw MSISDN logging, generic external errors |
| SQL injection | Data compromise | EF Core parameterization; no dynamic SQL from request fields |
| Operator 5xx/malformed data | Incorrect failure assumption | conservative indeterminate classification |
| Database outage | Untracked external side effect | operator is never called until durable local claim commits |
| Client disconnect after local claim | stranded transaction if cancellation aborts work | post-claim operator/finalization use bounded internal lifetime rather than request cancellation |
| Replay after cache/TTL expiry | duplicate financial action | no financial idempotency TTL; reference remains durable |

## Residual risks

- The operator/local database cannot commit atomically; reconciliation remains necessary.
- Shared API key has coarse authorization and no per-agent attribution.
- Startup migrations use application credentials in the exercise. Production should split migration privileges.

## Security assumptions to validate against official scaffold

- Transport/TLS requirements.
- Operator authentication/secret handling.
- Whether any response/HTTP status definitively proves non-processing.
- Whether the operator itself honors client reference idempotency.
- Maximum amount/MSISDN/network constraints.
