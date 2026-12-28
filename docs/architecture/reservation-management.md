# Prompt 12 - Reservation Management (Stabilized)

Implements staff-assisted reservation creation, single-record lookup, queue listing, cancellation, collection, and hourly expiry using the existing 18-table PostgreSQL schema (US-15/16; BR-01, BR-06, BR-13, BR-16..19, BR-35).

## HTTP and authorization

All routes require `StaffOnly` (Library Assistant or Manager). Member records do not have login accounts, so staff select the registered `MemberId`; the API derives `CreatedBy` and checkout attribution from the authenticated staff JWT claim.

- `POST /api/v1/reservations` creates a `Waiting` reservation for an Active member and Active resource only when the resource has no Available copies. Rejections use the exact SRS `US-15 AC2` messages (`"Copies are available; borrow instead"`, `"Reservation already exists"`). `201 Created` returns a `Location` header pointing to `GET /api/v1/reservations/{id}`.
- `GET /api/v1/reservations/{id}` retrieves a single reservation with `MemberIdType`, `MemberIdNumber`, `LoanId`, and derived `QueuePosition`.
- `GET /api/v1/reservations` filters by member, resource, and status (blank status treated as omitted) and pages results in FIFO order.
- `PUT /api/v1/reservations/{id}/cancel` requires a non-null, non-whitespace reason of at most 200 characters (`null` returns `400 ValidationProblemDetails`, not `500`). Cancelling an `Allocated` hold verifies `copy.ResourceId == reservation.ResourceId` and `copy.Status == Reserved`, flushes the `Cancelled` status before reallocating (preventing non-deferrable `UX_Reservations_AllocatedCopyId` collisions when the next waiting `ReservationId` is lower), and allocates the copy to the next eligible Active member or resets it to `Available`.
- `POST /api/v1/reservations/{id}/collect` delegates to `LoanService.CollectReservationAsync` (sharing eligibility and loan-limit helpers with `CheckoutAsync`) and returns `CollectReservationResultDto` containing **both** the updated `ReservationDto` and the full `LoanReceiptDto` (`LoanId`, `DueDate`, `Items`) per `BR-13`/`US-16 AC3`.
- `ReservationExpiryJob` runs on the configurable `BackgroundJobs` schedule with non-overlap protection and bounded retry backoff. `ExpireDueAsync` captures `clock.UtcNow` once per iteration, isolates per-reservation failures so one poison-pill row cannot block remaining due holds, verifies `copy.ResourceId` and `copy.Status == Reserved`, verifies `HoldExpired` notification `MemberId` consistency, flushes `Expired` before reallocating, and creates `Pending` `HoldExpired` / `HoldAvailable` notifications.

## Queue and concurrency behavior

`ReservationAllocationService` is the single authoritative FIFO allocator used by `ReturnService`, cancellation, and expiry. It validates `copy.ResourceId == resourceId` and rejects `Damaged`/`Lost`/`Archived` copies.

Reservation workflows use PostgreSQL transactions following the global lock order **`Members (ASC) -> Copies (ASC) -> LoanItems (ASC) -> Resources (ASC) -> Reservations (ASC)`**:
- `CreateAsync` locks only the requesting member, the resource's copies (ASC), the resource, and its waiting reservations (ASC).
- `CancelAsync` and `ExpireDueAsync` lock the union of waiting reservations and the target `ReservationId` in a single `ORDER BY "ReservationId" FOR UPDATE` query and use a bounded 5x retry loop if `AllocatedCopyId` or the set of waiting member IDs changed during lock acquisition.
- `LoanService.CollectReservationAsync` verifies `copy.ResourceId == reservation.ResourceId`, checks for open `LoanItems`, catches `23505` unique violations as `409 Conflict`, and logs audit information.

## Verification

No schema migration was required. Automated tests cover `ReservationValidatorsUnitTests` (including `null` reason and blank status filter) and `ReservationManagementIntegrationTests` on PostgreSQL 16 (aligned `TestClock`, distinct members, exact SRS messages, `Location` header, `GET /{id}`, allocated cancel reallocation including `next.ReservationId < cancelled.ReservationId`, poison-pill expiry isolation, expired/ineligible collection, true post-mutation rollback, and `ReturnService` integration).
