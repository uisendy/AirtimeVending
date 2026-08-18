# Security Architecture

## Scope

The exercise requires only a shared API key. This implementation intentionally does not expand into user identity/RBAC, but it applies production-minded handling around that narrow mechanism.

## API key

- Header: `X-API-Key`.
- Comparison uses SHA-256 plus `CryptographicOperations.FixedTimeEquals` to avoid ordinary string-comparison timing differences.
- Empty/missing keys fail closed.
- The key is loaded from configuration and never hard-coded in application source.
- The API key is not logged.
- Health endpoints are unauthenticated to support runtime probes; they reveal only health state.

In production, terminate TLS before the API and never send the shared key over plaintext networks.

## Secret management

### Local

Preferred native workflow:

```bash
dotnet user-secrets set "ApiKey:Value" "<local-secret>" --project src/AirtimeVending.Api
dotnet user-secrets set "ConnectionStrings:Postgres" "<local-connection-string>" --project src/AirtimeVending.Api
```

An ignored `.env` may be used with local tooling. `.env.example` contains names only and development placeholders.

### Production

Inject secrets at runtime from an approved secret manager/platform facility, for example a managed secret store exposed as environment/file references. Do not:

- bake credentials into the image;
- pass secrets as Docker build arguments;
- commit production `appsettings.*.json`;
- write secret values to deployment logs;
- share one long-lived key across unrelated environments.

Rotate keys using an overlap/dual-key mechanism or gateway if zero-downtime rotation is required; the exercise keeps a single key for simplicity.

## Database identity

Production should use a dedicated application database role with only required DML rights after migrations. A separate migration role may own DDL. Do not run as the PostgreSQL superuser.

## Container hardening

The runtime image:

- uses the official ASP.NET runtime image;
- copies only published output from the build stage;
- runs as the image's non-root `app` user;
- disables .NET diagnostics in the container by default;
- contains no source-tree secret files.

A production pipeline should additionally pin approved base-image digests, scan images, generate SBOMs, and sign artifacts.

## Input handling

FluentValidation rejects invalid structural data before business processing. EF Core parameterizes generated SQL. No user-controlled SQL is constructed. Client references/MSISDN/network lengths and formats are bounded.

## Logging and privacy

Structured logs include:

- vend ID;
- client reference;
- amount in minor units;
- state/outcome category;
- correlation ID.

Raw MSISDN is deliberately excluded from application logs. Operator response bodies are not logged; only bounded error descriptions may be persisted where required for transaction investigation.

## Denial of service / abuse

A shared API key does not provide per-agent rate limiting. A larger deployment should enforce request rate/size limits at an API gateway/reverse proxy, while ensuring throttling does not change idempotency semantics.

## Failure behavior

Expected failures become bounded Problem Details responses. Unexpected exceptions are logged server-side and return a generic 500 without stack traces or secret/configuration detail.
