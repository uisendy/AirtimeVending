# Ledger Design

## Money representation

All monetary values are stored as signed 64-bit integer minor units (`long` / PostgreSQL `bigint`). `float` and `double` are prohibited for balances/transaction amounts.

## Double entry

Each movement creates a `LedgerJournal` containing exactly one debit and one equal credit in this scoped implementation. This makes balance equality visible in the schema and straightforward to test.

Accounts used in the exercise:

| Code | Purpose |
|---|---|
| `AGENT_WALLET_LIABILITY` | Value attributable to agent funding in this simplified aggregate ledger |
| `VEND_SUSPENSE_LIABILITY` | Reserved value while operator outcome is in flight/unknown |
| `OPERATOR_PAYABLE` | Value confirmed as payable/settleable to the operator |

The exercise does not require funded-wallet/account onboarding, so these are aggregate control accounts rather than per-agent subledgers.

## Posting lifecycle

### Reservation — before operator call

```text
Debit  AGENT_WALLET_LIABILITY
Credit VEND_SUSPENSE_LIABILITY
```

The Vend, reservation journal and started operator attempt are persisted in one transaction before remote I/O.

### Capture — confirmed success

```text
Debit  VEND_SUSPENSE_LIABILITY
Credit OPERATOR_PAYABLE
```

### Release — definite failure

```text
Debit  VEND_SUSPENSE_LIABILITY
Credit AGENT_WALLET_LIABILITY
```

### Indeterminate outcome

No new journal is posted. Reserved value remains in suspense until reconciliation proves whether capture or release is correct.

## Controls

- `amount_minor > 0` database check constraints.
- `UNIQUE(vend_id, posting_type)` prevents duplicate reservation/capture/release posting for one vend.
- Journal factory creates equal debit/credit entries by construction.
- Integration/unit tests recompute debit and credit totals for every journal.
- A **deferred PostgreSQL constraint trigger** independently recomputes each affected journal at transaction commit and rejects it unless total debits equal total credits and are positive.
- Explicit posting types make lifecycle entries auditable rather than inferred from timestamps.

The trigger is deferred so the two sides can be inserted as separate rows inside one transaction without creating a temporarily invalid intermediate state. The domain factory remains the first line of defense; the database trigger is an independent backstop.

## Reversals

Financial corrections should use new compensating journals rather than mutating historical entries. The exercise only needs release after a definite failure; a mature reconciliation module would record explicit resolution/reversal posting types with operator settlement evidence.
