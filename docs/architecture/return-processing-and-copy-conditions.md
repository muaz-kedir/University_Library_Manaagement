# Task 10 - Return Processing and Copy Conditions

## Scope

Implements F-12 / US-13 and BR-17, BR-18, BR-20 through BR-25 for staff-assisted individual loan-item returns and lost/missing reports. The existing 18-table schema and approved Task 9 APIs are unchanged. The only reservation and notification operations are those needed for a successful Good return.

## API contracts

Both endpoints require an authenticated Library Assistant or Manager via `StaffOnly`. The server obtains `ReturnedBy` from the validated staff claim, never from request data.

`GET /api/v1/returns/open-items?memberId=12&page=1&pageSize=10`

Optional filters: `memberId`, `idType` (`University`/`National`; blank/whitespace values are treated as omitted), `idNumber`, `copyId`, `loanItemId`, `barcode`, `resourceTitle`. Filters combine with AND; text filters use parameterized PostgreSQL `EF.Functions.ILike` substring matching with explicit `\` escaping (so `%`, `_`, and `\` are matched literally). No `pg_trgm` GIN indexes or migrations are introduced. Results include Active and Overdue items only, sorted by LoanItemId ascending, with the loan/item/member/copy/resource identifiers, member name and ID type/number, barcode, title, checkout date, current due date, renewal count, stored status and calculated current overdue days. Matching multiple items returns a paginated list, not an automatic selection. Page size is 1-100; an empty result returns an empty list.

`POST /api/v1/returns`

```json
{"loanItemId": 42, "returnCondition": "Good", "returnNote": "Checked at desk"}
```

Accepts exactly Good, Damaged or Lost/Missing. Non-Good conditions require a nonblank note; all notes are at most 300 characters before trimming. Optional blank notes are stored as null. A successful response (HTTP 200) includes loan, item, member, copy and resource IDs; condition and note; UTC timestamp; authenticated actor; due date and final overdue days; item and copy status; and nullable allocation details (reservation/member/copy IDs, allocation time, deadline).

Errors use existing ProblemDetails handling: 400 invalid input, 401 invalid or absent authentication, 403 forbidden, 404 missing item, 409 already closed or inconsistent physical copy state (or a queue change requiring retry). Unexpected persistence failures roll back and use the existing exception handler.

## Condition workflows

| Return condition | Loan item | Copy | Reservation | Note |
| --- | --- | --- | --- | --- |
| Good | Closed | Available or Reserved | Allocate next eligible Waiting reservation, if any | Optional |
| Damaged | Closed | Damaged | None | Required |
| Lost/Missing | Closed | Lost | None | Required |

An outstanding Active or Overdue item must correspond to a Borrowed copy. The borrower may return regardless of member status, borrowing limit, renewal settings or other overdue items. Return does not change member status, checkout details, due date, renewal count, previous renewal records or sibling loan items. Duplicate attempts conflict without overwriting history. Non-Good copies become visible to the future resolution workflow; no Manager decision is fabricated.

The server samples UTC after locking and calculates the corresponding library-local calendar date using IClock.LibraryTimeZone. Final overdue days = max(0, local return date DayNumber minus current due date DayNumber). This handles active but past-due rows, renewed due dates, calendar boundaries and loss reports. No fines are calculated.

## Atomic persistence and lock protocol

One PostgreSQL transaction persists the item's closure, copy state, and (for Good returns only) any next reservation allocation and HoldAvailable notification. A failure rolls back the whole transaction. The member/copy/item/resource lock order remains compatible with Task 9 and existing checkout/status workflows.

For Good returns, first read potential Waiting member IDs without tracking, then lock the borrower and all potential reservation recipients in ascending MemberId order. Only then lock the copy, item, resource and Waiting reservation rows (ascending ReservationId). This avoids acquiring a second member lock at the end of the circulation lock sequence, including implicit foreign-key locking on notification inserts. Re-evaluate the queue after acquiring locks: if it contains a member not already locked, rollback the read-only attempt and retry from the beginning (up to five attempts; then 409). All decision state is freshly read after locks. Damaged and Lost/Missing need only the borrower lock before the remaining circulation locks.

Only Waiting reservations for the same resource are considered; order by CreatedAt then ReservationId, skip non-Active members without modifying their reservations. Allocate one eligible reservation using the singleton configured CollectionPeriodHours; missing settings fail atomically instead of silently using a different period. Allocation sets AllocatedCopyId, AllocatedAt and CollectionDeadline, and the copy becomes Reserved without an externally visible Available intermediate state. The unique database constraints remain the final guard against duplicate allocations and hold notifications. An existing HoldAvailable record for the same reservation and member is preserved rather than duplicated; an inconsistent member reference causes a conflict.

## Teammate integration boundaries

- **Task 11:** Manager-only damaged/lost resolution remains external. Closed item, note, condition and copy status provide pending-resolution data.
- **Task 12:** Only the return-triggered allocation helper inside ReturnService is implemented. Future queue writers must coordinate the same resource lock and member-first deterministic ordering (including potential notification recipients), then copy/item/resource/queue locks as appropriate. The protocol cannot guarantee correctness with future code that bypasses these locks. No reservation creation, cancellation, collection or expiry APIs are added.
- **Task 13:** Persist HoldAvailable as Pending, attempt count zero, no sent timestamp, with reservation/member references. Closing an item excludes it from future open-overdue selection. Existing overdue notifications are retained, not falsely marked Sent; Task 13 must recheck item state before generating or dispatching stale reminders. SMTP delivery, retries and jobs are out of scope.

## Automated verification

`ReturnValidatorsUnitTests` covers conditions, ID and pagination rules, empty/whitespace `idType`, mandatory notes and the schema length limit. `ReturnProcessingIntegrationTests` uses the existing disposable PostgreSQL fixture, real JWT staff authentication and deterministic circulation clock. Tests cover lookup (including empty `idType` and `ILike` wildcard escaping), statuses, local calendar arithmetic, revised due dates, history preservation (including `OverdueReminder` retention on both `Good` and `Lost/Missing` closures), reservation ordering and state exclusions, notification persistence, authentication, conflicting returns, concurrent renewal/return and concurrent returns on one resource, deterministic bounded 5-attempt queue-change retry (both recovery and `409` exhaustion via `DbCommandInterceptor`), and forced persistence failures. `ReturnService` emits structured, non-sensitive log entries via `ILogger<ReturnService>` for successful returns, queue-change retries, conflict rejections, and exhausted retries. Execute these tests and the full regression suite in the isolated Linux Docker test environment; compilation alone is not evidence of runtime success.
