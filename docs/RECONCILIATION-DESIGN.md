# Future Reconciliation Design (Not Implemented)

The exercise explicitly excludes building the reconciliation worker, but the runtime model leaves a path forward.

## Inputs

A future process would use:

- operator settlement file / authoritative operator status data;
- `client_reference` and any operator reference;
- local `Vend` state;
- operator attempt evidence;
- reservation/capture/release journals.

## Candidate process

1. Select stale `Pending` and `ReconciliationRequired` transactions older than an operational threshold.
2. Match against authoritative settlement evidence by operator reference/client reference and canonical transaction fields.
3. If external success is proven and no capture exists, post exactly one Capture journal and move Vend to `Succeeded` through a dedicated reconciliation transition.
4. If non-processing is proven and no release exists, post exactly one Release journal and move Vend to `Failed`/resolved failure.
5. If evidence conflicts or is absent, leave unresolved and raise an operational exception rather than guessing.
6. Persist reconciliation source, file/batch identifier, matched row, resolver/version and timestamp for audit.

## Idempotency of reconciliation

The same `(vend_id, posting_type)` database uniqueness constraint protects repeat file processing. A production implementation should also store settlement-row identity/batch hashes so importing the same file twice is harmless.

## Concurrency

Reconciliation must coordinate with any live finalization. It should lock/reload the Vend inside the resolution transaction and check current state/postings before making a change. State-transition methods would be extended deliberately for reconciliation rather than exposing arbitrary status setters.
