# Security Policy

## Reporting a vulnerability

Do not place vulnerability details, credentials, customer identifiers, or exploit material in public issue trackers. Report security findings through the organization's approved private security channel and include reproduction steps, affected version, impact, and suggested mitigation when known.

## Secrets

- No production secret belongs in Git, Docker images, source code, logs, test fixtures, or documentation.
- Local secrets should use `.NET user-secrets`, environment variables, or an ignored `.env` file.
- Production secrets must be injected by the deployment platform from an approved secret manager.
- Shared API keys require rotation and access control; the development fallback in `compose.yaml` is not production-safe.

## Dependency and source controls

Run before release:

```bash
dotnet list src/AirtimeVending.Api/AirtimeVending.Api.csproj package --vulnerable --include-transitive
dotnet format AirtimeVending.slnx --verify-no-changes
dotnet test AirtimeVending.slnx -c Release
```

A production pipeline should additionally generate an SBOM, scan the container, sign release artifacts, and verify provenance.

## Sensitive logging

Logs may contain transaction identifiers, client references, state, error category, and timing. They must not contain API keys, database credentials, raw authorization headers, or unnecessary customer data. Raw MSISDNs are intentionally not logged by application code.

See `docs/SECURITY-ARCHITECTURE.md` and `docs/THREAT-MODEL.md`.
