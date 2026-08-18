# Docker Acceptance Test Plan

This plan demonstrates the deployed application through its public HTTP API and the development PostgreSQL database. It complements the automated xUnit suite; it does not replace it.

## Safety and prerequisites

Use only the local Docker Compose environment. The script creates durable development records with a unique `ACCEPT-<UTC timestamp>` prefix so they can be inspected afterwards. It does not delete existing data or reset the Compose volume.

Start the system and wait for PostgreSQL readiness:

```powershell
docker compose up --build
Invoke-WebRequest http://localhost:8080/health/live
Invoke-WebRequest http://localhost:8080/health/ready
```

Run the complete HTTP acceptance flow:

```powershell
.\scripts\acceptance.ps1
```

If the local PowerShell execution policy blocks unsigned project scripts, use a process-only bypass (it does not change the machine policy):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\acceptance.ps1
```

Add database assertions when Docker CLI access is available:

```powershell
.\scripts\acceptance.ps1 -VerifyDatabase
```

## What the acceptance script proves

| Scenario | Expected result |
|---|---|
| Liveness and readiness | Both health endpoints return `200`. |
| Missing API key | `401 Unauthorized`. |
| Invalid amount | `400 Bad Request`. |
| New request | `201 Created`. |
| Exact replay | `200 OK`; the original transaction is reused. |
| Same reference, different value | `409 Conflict`. |
| Explicit operator rejection (`1111`) | `201 Created` with a durable `Failed` transaction. |
| Timeout-after-commit (`2222`) | `202 Accepted`, preserving the transaction for reconciliation. |
| Malformed success (`3333`) and operator `503` (`4444`) | `202 Accepted`; the outcome is not guessed. |
| Ten simultaneous identical requests | Exactly one `201`; all other responses are replay/current-state responses. |
| Optional database inspection | One vend for the concurrent reference and no unbalanced journal. |

The local operator suffixes are development-only behavior. Their meaning is defined in [OPERATOR-CONTRACT.md](OPERATOR-CONTRACT.md).

## Automated test gate

The automated suite starts an isolated PostgreSQL container and replaces the external operator with a counting test double. This is important: it proves the database is the concurrency authority and asserts exactly one operator call rather than inferring it from HTTP responses.

```powershell
.\scripts\verify.ps1
```

The critical evidence is the ten-request and one-hundred-request idempotency tests, together with the test that directly attempts to corrupt a persisted journal and expects PostgreSQL to reject it.

## Production operator contract test

The official operator scaffold is not included in this repository. Before production use or take-home submission, configure `Operator__BaseUrl` for that scaffold and add contract fixtures for every documented success, rejection, timeout, malformed-response and server-failure shape. Do not alter the service's idempotency or reconciliation behavior to accommodate a different wire format; adapt only the operator adapter and its contract tests.
