# Prompt 12 - Reservation Management

Implements staff-assisted reservation creation, queue listing, cancellation, collection, and hourly expiry using the existing 18-table PostgreSQL schema (US-15/16; BR-01, BR-06, BR-16..19, BR-35).

## HTTP and authorization

All routes require `StaffOnly` (Library Assistant or Manager). Member records do not have login accounts, so staff select the registered `MemberId`; the API derives `CreatedBy` and checkout attribution from the authenticated staff claim.

- `POST /api/v1/reservations` creates a `Waiting` reservation for an Active member and Active resource only when the resource has no Available copies. A partial unique index remains the concurrency referee for one Waiting/Allocated reservation per member and resource.
- `GET /api/v1/reservations` filters by member, resource and status and pages results in FIFO order.
- `PUT /api/v1/reservations/{id}/cancel` requires a reason of at most 200 characters. Waiting and Allocated reservations can be cancelled. Cancelling an allocated hold releases the copy and assigns it to the next eligible Active member, if one is waiting.
- `POST /api/v1/reservations/{id}/collect` accepts only an Allocated hold before its deadline. It delegates atomic loan and item creation to `LoanService.CollectReservationAsync`, closes the reservation as Collected, and changes the copy from Reserved to Borrowed in one transaction. The normal active-member, overdue and maximum-loan restrictions apply.
- `ReservationExpiryJob` checks hourly. An expired allocation is closed as Expired, queues a `HoldExpired` email, and offers the copy to the next eligible Active member or makes it Available.

## Queue and concurrency behavior

`ReservationAllocationService` is the single allocation implementation used by returns, cancellation, and expiry. Queue selection is ordered by `CreatedAt ASC, ReservationId ASC`; inactive members are skipped without reordering or closing their waiting reservations. Allocation uses the configured singleton `CollectionPeriodHours` and persists `AllocatedAt` and `CollectionDeadline`. `HoldAvailable` and `HoldExpired` notifications are persisted as Pending; SMTP delivery remains outside this module.

Reservation workflows use PostgreSQL transactions and follow the global order `Members ASC -> Copies ASC -> LoanItems ASC -> Resources ASC -> Reservations ASC` where those rows are involved. The Resource row serializes queue changes against return-triggered allocation. Creation takes member locks before the resource lock; collection uses the existing LoanService workflow. No schema migration was required.

## Tests

`ReservationValidatorsUnitTests` covers positive IDs, cancellation-reason length/content, and paging. `ReservationManagementIntegrationTests` uses the existing isolated PostgreSQL fixture for API creation/duplicate handling, available-copy rejection, inactive-member and anonymous access, concurrent duplicate requests, cancellation, FIFO expiry allocation with inactive-member skipping and notifications, collection state transitions, and rollback after a PostgreSQL foreign-key failure. These tests require the fixture's PostgreSQL connection setting.

## Assumptions for review

The SRS-derived project memory describes staff-assisted reservation of a resource, with `MemberId` supplied by staff because members have no accounts. It does not define a reservation-specific actor authorization beyond staff access, so cancellation is available to both StaffOnly roles. A cancelled allocated hold has no separate notification type in the approved schema; cancellation therefore does not create an email notification.
