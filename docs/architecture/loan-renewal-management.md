# Task 9 — Loan Renewal Management

## Scope and business rules

Staff record a completed decision for a single loan item (F-11, US-12). No member account, pending request, reservation mutation, return operation or database migration is introduced.

| Rule | Enforcement |
| --- | --- |
| BR-04 | Read the current category duration, maximum renewals and renewal permission. Existing due dates are unchanged until a successful renewal. |
| BR-06 | Only an Active borrower can be approved. |
| BR-14 | Require an Active, non-overdue item whose linked copy has status `Borrowed`, with a renewal count below the category maximum and renewal permission. Add the category duration to the old due date and increment the count once. |
| BR-15 | A Waiting reservation for the same resource by another member blocks approval with `Resource has pending reservations`. Other statuses, resources and the borrower's own reservation do not block approval. |
| BR-32 | Any other open overdue item belonging to the borrower blocks approval, including an Active item whose due date is past. Closed historical items are excluded. |

`RenewalService` evaluates the member status, item state (overdue, then `Active`), physical copy status (`Borrowed`), other overdue items, category and reservations in that order for approval attempts. An incompatible copy status (e.g., `Damaged`, `Lost`, `Archived`, `Available`, `Reserved`) is durably rejected with `Physical copy is {Status}.` without altering the item or copy. An explicit staff rejection records the trimmed staff reason without trying to approve. If multiple rules fail, the first failed approval rule is recorded.

> **Team-lead ambiguity note:** Neither the Mini-SRS (`US-12`) nor the Revised Logical Schema (§3.14) explicitly prohibits recording an explicit staff `Decision = "Rejected"` against a `Closed` historical loan item (nor specifies a `409 Conflict` error for it). Current behavior is intentionally preserved so desk rejections remain auditable; revisit if the product owner wants closed items locked against new explicit rejection entries.

## HTTP contracts

Both routes require JWT authentication with the existing `StaffOnly` policy (Assistant or Manager). Staff attribution is taken from the validated staff claim; unknown JSON fields never supply authoritative data.

### POST `/api/v1/loans/{loanId}/renewals`

Approval attempt (decision defaults to `Approved` when omitted):

```json
{ "loanItemId": 42 }
```

Explicit rejection:

```json
{ "loanItemId": 42, "decision": "Rejected", "rejectionReason": "Borrower withdrew request" }
```

`loanItemId` and the route's numeric `loanId` must be positive. Only `Approved` and `Rejected` are accepted. The explicit rejection reason is nonblank and at most 200 characters; an approval attempt must omit it.

HTTP 200 represents a successfully **recorded decision**, not necessarily an approved renewal. For example:

```json
{
  "loanId": 12,
  "renewal": {
    "renewalId": 8,
    "loanItemId": 42,
    "requestedAt": "2027-03-05T09:00:00Z",
    "decision": "Approved",
    "rejectionReason": null,
    "oldDueDate": "2027-03-10",
    "newDueDate": "2027-03-24",
    "processedBy": 3
  },
  "dueDate": "2027-03-24",
  "renewalCount": 2,
  "status": "Active"
}
```

A rejected decision has `decision: "Rejected"`, a nonblank `rejectionReason`, `newDueDate: null`, and the unchanged current `dueDate`, `renewalCount` and `status`. Clients must inspect `renewal.decision`; the HTTP response confirms audit persistence. Malformed requests, invalid positive-ID checks and pagination use 400; invalid/absent auth uses 401; forbidden roles use 403; missing loans/items or a loan-item ownership mismatch use 404. A non-integer route does not match. Unexpected failures use existing ProblemDetails handling (500 for unexpected errors). Invalid requests and failures do not create fabricated history.

### GET `/api/v1/loans/{loanId}/renewals?page=1&pageSize=10`

Returns HTTP 200 with `PagedResult<RenewalHistoryDto>` (empty items if no recorded decisions). Includes both decisions, item ID, UTC time, original and new due dates, reason and processing staff ID. Order: `RequestedAt DESC, RenewalId DESC`; page size 1–100. Missing loan: 404. No member names or sensitive staff data are exposed.

## Atomic decision and locking

1. Begin a PostgreSQL transaction and resolve the target loan item and its immutable loan/member/copy/resource identifiers without tracking.
2. Acquire row locks in order: member, copy, loan item, resource. The member lock coordinates with checkout and member status administration; the item lock prevents lost updates and protects against closure while the decision is processed.
3. Load fresh item, member, category and copy state after the locks. Read `IClock.LibraryToday` and `UtcNow` after locks; if midnight separates the readings, derive the calendar date from the timestamp in the library time zone. DateOnly arithmetic handles calendar boundaries.
4. On approval update only the targeted item's due date and renewal count; on rejection leave it unchanged. Add one `RenewalRequests` record in either case.
5. Save and commit both changes atomically before responding. Exceptions before commit dispose/roll back the transaction. Rejections are not thrown as uncommitted business exceptions.

Concurrent approvals for the same borrower serialize on the member and item rows; eligibility and due date are re-read after lock acquisition. A repeated request is a new staff decision, not an idempotent retry. The category policy is evaluated as observed at decision time; policy changes are not retroactively applied to previously stored dates.

## Cross-module coordination

Task 10 must follow member → copy → loan item locking (ascending IDs when multiple rows are needed), with current state read after locks. Task 12 must coordinate reservation queue writes using the resource row and adopt a compatible global lock order, including any copies or members it needs to lock. The resource lock is held during renewal checks, but cannot guarantee serialization with future code that updates reservation status without taking the same lock. Those modules are not implemented or tested here. Future overdue jobs must avoid stale writes and coordinate with loan-item updates.

## Tests

`RenewalValidatorsUnitTests` checks identifiers, decision values, reason requirements/length and pagination. `LoanRenewalIntegrationTests` uses the existing PostgreSQL fixture to create an isolated test database, real JWT logins and a deterministic circulation clock. It covers successful item-level renewal (with a `Borrowed` copy), incompatible copy statuses (`Damaged`, `Lost`, `Archived`, `Available`, `Reserved`), category rules, persisted rejection, overdue and closed items, reservation status/resource/borrower distinctions, explicit rejection, history paging, invalid requests, staff identity, simultaneous approvals and rollback after a forced history insertion failure. The fixture never targets a shared database for destructive operations.

`RenewalService` reuses the registered `IValidator<RenewalRequestDto>` and `IValidator<RenewalHistoryQueryDto>` validators (mapped to `400 ValidationProblemDetails` by `GlobalExceptionHandler`) and emits structured log entries via `ILogger<RenewalService>` containing non-sensitive IDs and decision outcomes only.

Execution requires the .NET 8 SDK, an explicitly configured test PostgreSQL connection and the repository's normal dependencies. Test source coverage is not evidence of passing tests; see the implementation completion report for actual results.
