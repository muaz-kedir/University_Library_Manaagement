# Task 13 - Email Notifications, Overdue API, and Background Jobs (Stabilized)

## Responsibilities and integration

- `OverdueProcessingService` owns daily overdue state changes and persisted reminder creation (`BR-24`, `BR-25`, `BR-35`). It uses `IClock`, isolates per-item failures inside independent PostgreSQL transactions, and never performs SMTP I/O.
- `OverdueQueryService` + `OverdueController` expose `GET /api/v1/overdue` (`StaffOnly`, `US-17 AC3`), returning open overdue loan items with derived `OverdueDays` (no fines), member category filter, sorting by `overdueDays` or `dueDate`, and pagination without exposing member email or phone numbers.
- `ReservationService.ExpireDueAsync` and `ReservationAllocationService` remain the sole reservation expiry and allocation implementations, persisting `HoldExpired` and `HoldAvailable` records atomically with reservation/copy changes.
- `NotificationDeliveryService` validates targets (including eagerly loading `LoanItem.Loan`), composes messages in library local time (`Africa/Addis_Ababa`, `EAT`) via `NotificationMessageFactory`, sends via MailKit `SmtpEmailSender`, and records outcomes in `EmailNotifications`.
- `OverdueProcessingJob`, `ReservationExpiryJob`, and `NotificationDispatchJob` are configured via `BackgroundJobsOptions` (`Enabled`, `RunOnStartup`, intervals, `MaxConsecutiveFailures`, `RetryBackoffMinutes`), enforce non-overlap via `SemaphoreSlim`, and use bounded failure backoff. Integration test hosts set `BackgroundJobs:Enabled = false`.

## Three-phase SMTP delivery (no row locks during network I/O)

Preserving the approved 18-table schema (no new table or migration), `NotificationDeliveryService` processes each pending notification in three phases:

1. **Claim & validate:** Acquire a PostgreSQL session-level advisory lock (`pg_try_advisory_lock`) keyed by `(namespace, EmailId)` so concurrent workers skip claimed rows immediately and crashed sessions release locks automatically. In a short transaction following the global lock order (`Members ASC -> Copy -> LoanItem -> Resource -> Reservation -> EmailNotification SKIP LOCKED`), re-read the full target graph (including `LoanItem.Loan`), verify eligibility/suppression and `AttemptCount < 3`, build the message, and **commit/rollback to release all table row locks**.
2. **Send SMTP outside all transactions:** Invoke `IEmailSender.SendAsync` with zero active database transactions or row locks.
3. **Record outcome:** In a short separate transaction (with a bounded 10-second non-shutdown timeout), persist `Sent`/`SentAt` or increment `AttemptCount`, set safe `LastError` (`ex.GetType().Name` only, never secrets), and mark `Failed` on attempt 3. Release the advisory lock in `finally`.

**Delivery guarantee note:** SMTP and PostgreSQL cannot guarantee strict exactly-once delivery if the process crashes *after* SMTP accepts a message and *before* Phase 3 commits `Sent`. Committed `Sent` rows are never resent, and the short Phase 3 non-shutdown commit reduces the window to near zero.

## Rules

- Overdue reminders run daily on library-local days `1, 4, 7, ...`; `(LoanItemId, ReminderDate)` uniqueness with `INSERT ... ON CONFLICT DO NOTHING` makes concurrent daily runs idempotent.
- Closed, `Lost/Missing`, renewed (`DueDate >= LibraryToday`), and mismatched-`MemberId` notifications are suppressed without SMTP attempts (`Status = Failed`, `AttemptCount = 0`).
- Hold emails validate reservation state (`Allocated` for `HoldAvailable`, `Expired` for `HoldExpired`) and `MemberId`; `HoldAvailable` prints `CollectionDeadline` in `EAT`.
- Each record has a hard cap of `3` SMTP attempts total. Per-record `try/catch` fault isolation guarantees one malformed row never stops the batch.

## MailKit SMTP configuration

Uses **MailKit `4.18.2`** (`MimeKit`) with mandatory TLS (`StartTls` on port `587` or `SslOnConnect` on port `465`; plaintext `None` is rejected), explicit `TimeoutMs` (default `15000` ms, bounded `1000..120000`), proper `DisconnectAsync(quit: true)` disposal, and `CancellationToken` support.

`SmtpOptionsValidator` runs via `.ValidateOnStart()`. When `Smtp:Enabled = true`, invalid `Host`, `Port`, `FromAddress`, `SecurityMode`, `TimeoutMs`, or missing `Password` (with `Username`) fails fast at startup. Credentials live strictly in environment variables or user-secrets (never committed).

## Verification

Verified on PostgreSQL 16 with zero warnings and zero errors: message-factory unit tests (`EAT` deadline), `OverdueQueryValidator`/`SmtpOptionsValidator`/job-backoff unit tests, delivery integration tests (including **`FOR UPDATE NOWAIT` proof** that SMTP executes outside all row locks, `HoldAvailable`, `HoldExpired`, `OverdueReminder`, `MemberId` mismatch, `Lost/Missing`, renewed-item suppression, 3-attempt cap, secret redaction, concurrent `pg_try_advisory_lock` dispatch, and cancellation), overdue processing tests (days 1/4/7, concurrent runs, `Closed`/`Lost/Missing` stop), and `GET /api/v1/overdue` API tests (401 auth, filtering, sorting, empty results, no email/phone exposure).
