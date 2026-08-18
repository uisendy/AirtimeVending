# Deployment Standard

## Exercise deployment

For local review:

```bash
docker compose up --build
```

This starts PostgreSQL, the development-only operator simulator, and the API.

## Production principles

The exercise excludes cloud/Kubernetes/Terraform/CI configuration. A production deployment should nevertheless satisfy the following standards.

### Immutable artifact

- Build once from a reviewed commit/tag.
- Use the same signed container artifact through environments.
- Do not rebuild with environment-specific secrets.
- Record source commit, image digest, version and migration set in the release evidence.

### Configuration and secrets

Inject environment-specific values at runtime:

- `ConnectionStrings__Postgres`;
- `ApiKey__Value`;
- `Operator__BaseUrl`;
- `Operator__TimeoutSeconds`.

Production values must come from an approved secret/configuration service. Do not use the development defaults in `compose.yaml`.

### Networking

- TLS for client-to-service and operator traffic outside trusted local networks.
- Restrict PostgreSQL network access to the service/migration identities.
- Egress restrict the API to required operator/infrastructure destinations where practical.
- Do not publish the database to the public network.

### Database migrations

The application only calls `Database.MigrateAsync()` when `Database:AutoMigrate=true`. The default is false; Docker Compose/test hosts enable it for one-command operability. Production should keep it false and use a controlled pre-deployment migration step with a dedicated migration identity:

1. back up/verify recovery point when migration risk requires it;
2. execute compatible forward migration;
3. verify schema/version;
4. deploy application replicas;
5. monitor readiness/error/idempotency/reconciliation metrics.

Use expand/contract migrations for zero-downtime incompatible schema changes.

### Readiness and rollout

- `/health/live`: process health only.
- `/health/ready`: database connectivity.
- Keep an instance out of load balancing until readiness passes.
- Use a rolling/canary deployment in larger environments.

### Rollback

Application rollback must not blindly roll back financial data. If a code release is reverted:

- preserve all new transaction/journal records;
- confirm older code is schema-compatible;
- use forward data repair/migrations where necessary;
- never delete uncertain/settled financial transactions as a rollback shortcut.

### Post-deployment verification

- health endpoints pass;
- one controlled vend path succeeds in an approved non-production environment;
- duplicate replay does not create another operator attempt;
- logs include correlation IDs and no secrets;
- unresolved/reconciliation counts do not unexpectedly increase.
