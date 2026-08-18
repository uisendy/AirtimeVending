# Assumptions and Scope Boundaries

This document separates facts stated by the candidate brief from implementation assumptions made only where the brief is silent.

## Stated by the brief

- The service accepts client reference, MSISDN, network and amount.
- The same reference may be retried aggressively and concurrently.
- Same reference with a different amount must be treated intentionally.
- Every value movement is double entry.
- Money is stored in integer minor units; floating point is prohibited.
- In-flight, successful and failed states must be explicit data.
- The operator has several deterministic failure shapes, including a timeout after remote commit.
- Unknown remote outcomes must not be guessed.
- Every transaction must be terminal or have an explicit later-resolution path.
- One Docker Compose command must start the solution.
- A shared API key is sufficient authentication.
- Reconciliation/background retry workers are design-only and out of scope.

## Deliberate implementation assumptions

### Ledger control accounts

The brief requires double-entry books but does not specify a funded agent-wallet accounting model. The implementation therefore uses three aggregate control accounts to make every vend movement visible and balanced:

- `AGENT_WALLET_LIABILITY` - source/control account for the value allocated to the vend;
- `VEND_SUSPENSE_LIABILITY` - value reserved while the operator outcome is unresolved;
- `OPERATOR_PAYABLE` - value captured after proven success.

This is **not** an implementation of agent balance availability, overdraft prevention, wallet funding, commissions, fees or settlement cash movement. Those require product/accounting requirements that are not present in the brief.

### Operator wire contract

The official deterministic operator scaffold referenced by the brief was not present in the supplied materials used to build this repository. The HTTP wire adapter and development simulator are isolated assumptions. Before final submission against the official scaffold, align `Infrastructure/Operator/OperatorClient.cs` and Compose configuration to its exact endpoint/failure contract without changing the domain/idempotency design.

### Network and MSISDN normalization

The brief does not define aliases, country-code normalization or case folding. The service therefore validates bounded non-empty values but compares persisted values exactly rather than inventing normalization rules.

## Intentionally not assumed

The solution does not invent:

- concurrent wallet-balance reservation;
- per-agent funded balances;
- multi-tenancy;
- multiple operators;
- fees/commission logic;
- an automatic retry daemon;
- a reconciliation worker;
- OAuth/JWT/RBAC;
- Redis as a required correctness dependency.
