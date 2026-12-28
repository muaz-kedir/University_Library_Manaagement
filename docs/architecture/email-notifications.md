# Task 13 - Email Notifications and Background Jobs

## Responsibilities and integration

- `OverdueProcessingService` owns daily overdue state changes and persisted reminder creation. It uses `IClock` and never owns SMTP delivery.
- `ReservationService.ExpireDueAsync` and `ReservationAllocationService` remain the only reservation expiry and allocation implementations. They persist `HoldExpired` and `HoldAvailable` records in the same transaction as the reservation/copy state change.
- `NotificationDeliveryService` validates the persisted target and member association, composes a message, sends it through `IEmailSender`, and records the result in `EmailNotifications`.
- `OverdueProcessingJob` invokes overdue processing at 08:00 Africa/Addis_Ababa. `ReservationExpiryJob` invokes Task 12 expiry hourly. `NotificationDispatchJob` runs immediately on startup and then once per hour to deliver/retry Pending records.

## Rules

- Overdue reminders are persisted on local day one and every three days thereafter (day 1, 4, 7, ...). `ReminderDate` plus the approved unique index prevents duplicate records for an item and date. A renewed item whose due date is no longer past due, a closed item, or a Lost/Missing item is not sent a queued reminder.
- Every notification record has a maximum of three SMTP attempts total. Failure retains Pending until attempt three, then sets Failed. Success increments the attempt count, sets Sent/SentAt, clears LastError, and is not selected again. One delivery pass snapshots pending IDs and attempts each row once.
- HoldAvailable records originate inside allocation; HoldExpired records originate inside expiry. Delivery verifies the reservation still has the corresponding allocated or expired state and that MemberId matches.
- The existing model has no pending renewal state: renewal approval/rejection is synchronous. Therefore the overdue service treats the current due date/status as authoritative; a pending renewal cannot suppress reminders because that state cannot be represented.
- No notification-history API was added: an exact authorized route, filtering contract, and response shape are not specified by the available service requirements.

## Transactions, locks, and idempotency

Overdue processing handles each item in an independent PostgreSQL transaction. It locks `Members`, `Copies`, `LoanItems`, then `Resources`, and re-reads the item before writing. The reminder unique index arbitrates concurrent daily job runs (`INSERT ... ON CONFLICT DO NOTHING`). Existing Task 12 reservation transactions continue to own reservation and copy consistency.

Delivery locks target records in global order: member IDs ascending, copy, loan item, resource, reservation, then the notification row. `FOR UPDATE SKIP LOCKED` prevents concurrent workers from selecting the same notification. SMTP send and database state update occur within the notification transaction.

SMTP and PostgreSQL cannot guarantee exactly-once delivery across a process crash after SMTP acceptance and before the Sent commit. Committed Sent records are never resent; a crash in that narrow window can result in a later duplicate. The existing schema has no outbox/in-progress state or retry timestamp, and no schema change was authorized.

## SMTP configuration

Settings come from the `Smtp` configuration section, typically through environment variables `Smtp__Host`, `Smtp__Port`, `Smtp__Username`, `Smtp__Password`, `Smtp__FromAddress`, and `Smtp__FromName`. Port 587 uses TLS. Credentials are not stored in source control or included in error logs. This implementation uses the .NET `System.Net.Mail.SmtpClient` transport to avoid adding an uncached package while the environment cannot reach NuGet; .NET marks this transport obsolete. Replace it with the project-memory-preferred MailKit implementation when package restore is available and that dependency is approved.

## Database and tests

No table or migration was added. Existing PostgreSQL constraints enforce the three notification types, target XOR, ReminderDate rules, attempt range, SentAt consistency, foreign keys, and uniqueness.

Tests added: 3 message-factory unit tests; 4 PostgreSQL delivery tests (success/no resend, three-attempt cap, closed-item suppression, and concurrent dispatch); and 3 PostgreSQL overdue tests (day-one idempotency, day-four cadence, and closed-item stop). They use a fake sender and the isolated PostgreSQL fixture. They require PostgreSQL and the project's .NET 8 runtime; this environment could compile the solution on .NET 10 but could not execute the net8.0 test host or provide PostgreSQL 16.
