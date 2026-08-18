# Case Studies: How the Service Handles the Risky Scenarios

These scenarios are the recommended walkthrough order during code review.

## Case 1 - Ten identical requests arrive together

**Input:** same `clientReference`, MSISDN, network and amount in ten concurrent HTTP requests.

**Path:** validation -> PostgreSQL atomic claim -> one request inserts -> nine receive conflict/no insert -> one owner commits reservation and attempt -> only owner calls operator.

**Result:** one Vend, one operator attempt, one external vend, balanced Reservation + terminal journal. Duplicate callers receive current state.

**Why:** correctness belongs to a durable shared database invariant, not process memory.

## Case 2 - Same reference, same request after success

**Input:** a mobile retry after the original response was lost.

**Path:** atomic insert returns zero -> existing Vend loaded -> payload matches -> current result replayed.

**Result:** no operator call and no new ledger posting.

**Why:** retries are normal transport behavior and must not become new financial intent.

## Case 3 - Same reference, different amount/MSISDN/network

**Input:** an existing business identifier is reused with changed financial intent.

**Path:** existing Vend loaded -> `Matches` fails -> typed `Result` conflict -> Presentation maps to 409.

**Result:** no second operator call.

**Why:** silently replaying or overwriting would make the reference ambiguous and unauditable.

## Case 4 - Operator proves success

**Path:** Reservation already exists -> operator success is proven -> attempt succeeds -> Vend succeeds -> Capture transfers suspense to operator payable.

**Result:** explicit `Succeeded` state; Reservation and Capture journals each balance.

## Case 5 - Operator proves non-processing/rejection

**Path:** Reservation exists -> definite failure -> attempt failed -> Vend failed -> Release returns reserved value to the source control account.

**Result:** explicit `Failed` state; no value remains stranded in suspense.

## Case 6 - Timeout after the operator may already have committed

**Path:** call was dispatched -> local client receives timeout/ambiguous transport result -> no retry -> attempt becomes `Indeterminate` -> Vend becomes `ReconciliationRequired` -> Reservation stays in suspense.

**Result:** the system does not pretend failure and does not double-vend.

**Why:** a timeout describes our observation, not the operator's business outcome.

## Case 7 - Process crashes around the external call

There is no distributed transaction across PostgreSQL and the operator. A crash may leave a Vend `Pending` with a started attempt.

**Result:** operational/reconciliation procedures treat stale `Pending` as uncertain. They use durable attempt/reference/ledger evidence plus future authoritative settlement data; they never infer failure from age alone.

## Case 8 - Invalid request

**Input:** missing fields or non-positive amount.

**Path:** Minimal API endpoint filter executes FluentValidation before the feature handler.

**Result:** `400 ValidationProblem`; no database Vend, no ledger entry and no operator call.

**Why:** structural request validation should reject bad input before business/I/O, while database/business conflicts remain inside the handler/domain.

## Case 9 - Application bug/unexpected infrastructure failure

Expected business outcomes return `Result`. Unexpected exceptions are handled once by the global exception boundary, logged with correlation context and returned as generic 500 Problem Details.

**Why:** expected outcomes should not use exceptions; unexpected failures should not be swallowed into ambiguous success/business results.
