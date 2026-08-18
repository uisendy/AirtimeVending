# Operations Runbook

## Health

```bash
curl http://localhost:8080/health/live
curl http://localhost:8080/health/ready
```

`live` confirms the process can serve. `ready` includes PostgreSQL connectivity.

## Investigating a transaction at 03:00

Start with the `clientReference` supplied by the agent/support team.

1. Query the API:

```bash
curl -H 'X-API-Key: <key>' \
  http://localhost:8080/api/v1/vends/<clientReference>
```

2. Search structured logs for `ClientReference=<reference>` and the returned Vend ID/correlation ID.
3. Inspect the `vends` row and explicit status.
4. Inspect `operator_attempts` for started/completed status, operator reference and bounded failure code.
5. Inspect `ledger_journals` and `ledger_entries`:
   - Reservation should exist once.
   - Success should have Capture once.
   - Definite failure should have Release once.
   - ReconciliationRequired should normally retain Reservation only.
6. Never infer success/failure from age/timestamps alone.

## PostgreSQL diagnostic queries

Read-only examples:

```sql
SELECT id, client_reference, amount_minor, status, created_at, updated_at
FROM vends
WHERE client_reference = 'AGENT-REF-0001';
```

```sql
SELECT id, vend_id, attempt_number, status, operator_reference, error_code, started_at, completed_at
FROM operator_attempts
WHERE vend_id = '<vend-uuid>'
ORDER BY attempt_number;
```

```sql
SELECT j.posting_type, e.side, e.amount_minor, a.code AS account_code
FROM ledger_journals j
JOIN ledger_entries e ON e.journal_id = j.id
JOIN ledger_accounts a ON a.id = e.account_id
WHERE j.vend_id = '<vend-uuid>'
ORDER BY j.created_at, e.side;
```

Balance check:

```sql
SELECT
  j.id,
  SUM(CASE WHEN e.side = 'Debit' THEN e.amount_minor ELSE 0 END) AS debits,
  SUM(CASE WHEN e.side = 'Credit' THEN e.amount_minor ELSE 0 END) AS credits
FROM ledger_journals j
JOIN ledger_entries e ON e.journal_id = j.id
GROUP BY j.id
HAVING SUM(CASE WHEN e.side = 'Debit' THEN e.amount_minor ELSE 0 END)
    <> SUM(CASE WHEN e.side = 'Credit' THEN e.amount_minor ELSE 0 END);
```

Expected result: zero rows.

## Handling states

### `Succeeded`

No retry. Confirm Capture exists if investigating an accounting discrepancy.

### `Failed`

No retry under the same reference. Confirm Release exists. A new intentional vend requires a new client reference.

### `ReconciliationRequired`

Do **not** resend the vend. Preserve reservation and resolve using authoritative operator settlement/status evidence through the future reconciliation process.

### stale `Pending`

Treat as uncertain until proven otherwise. A process crash may have happened around external dispatch/finalization. Do not mark failed merely because it is old.

## Incident evidence

Capture:

- UTC incident time/window;
- client reference and Vend ID;
- correlation IDs;
- deployment/version;
- explicit vend/attempt states;
- operator/settlement evidence;
- journal rows/balance result;
- database/operator availability signals.

Avoid destructive “fixes” while evidence collection is ongoing.
