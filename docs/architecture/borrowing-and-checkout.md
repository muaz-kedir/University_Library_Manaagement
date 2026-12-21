# Borrowing and Checkout Management

Implements Prompt 8 (`US-11`, `BR-01`, `BR-04`, `BR-06`, `BR-11`, `BR-12`, `BR-13`, `BR-28`, `BR-32`, Logical Schema §3.12–§3.13) on branch `feat/prompt-8-borrowing-checkout`—**with zero schema changes and zero new migrations**.

## API Endpoints (`/api/v1/loans`)

| Route | Method | Policy | Description |
|---|---|---|---|
| `/api/v1/loans` | `POST` | `StaffOnly` | Atomic multi-copy checkout accepting `CopyIds` and/or `Barcodes`; returns `201 Created` with `LoanReceiptDto` (`LoanId` = receipt number) |
| `/api/v1/loans/{id}` | `GET` | `StaffOnly` | Retrieve checkout receipt by `LoanId` |
| `/api/v1/loans` | `GET` | `StaffOnly` | Paginated loan history (optional `?memberId=`) |

## Eligibility & Business Rules

1. **Member eligibility**: must exist (`404`), have `Status = 'Active'` (`409` if `Suspended`/`Inactive`, `BR-06`), and have **zero overdue loans** (`Status = 'Overdue'` OR past-due open loan `DueDate < LibraryToday`, `409`, `BR-32`).
2. **Borrowing limit (`BR-12`)**: `openLoansCount + requestedCopies <= MemberCategory.MaxLoans` (`409` otherwise).
3. **Copy eligibility (`BR-11`, `BR-28`)**: every copy must exist (`404`), belong to an `Active` resource (`409`), have `Status = 'Available'` (`409`: `"Copy {CopyId} is not available."`), and have zero open `LoanItems`.
4. **Due date (`BR-13`)**: `CheckoutAt = _clock.UtcNow` (UTC `TIMESTAMPTZ`); `DueDate = _clock.LibraryToday.AddDays(MemberCategory.LoanDurationDays)` (`Africa/Addis_Ababa`, `EAT` / UTC+3).
5. **Receipt (`BR-13`, Schema §3.12)**: `LoanId` serves as the receipt number; returns member, category, staff actor, checkout time, and every `LoanItem` with its `DueDate`.

## PostgreSQL Transaction & Concurrency Strategy

All checks and writes execute inside **one explicit PostgreSQL transaction** with deterministic deadlock-free row locking:

1. `SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE` — coordinates directly with `MemberService.TransitionStatusAsync` (Prompt 7) and concurrent checkouts for the same member.
2. Sort all resolved `CopyId`s ascending and acquire `SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE` per copy — prevents deadlocks across overlapping multi-copy checkouts and serializes competing checkouts for the same copy.
3. Database partial unique index **`UX_LoanItems_OpenCopyId` (`WHERE "Status" <> 'Closed'`)** acts as final referee (`23505` mapped to `409 Conflict`).
4. Any failure rolls back the entire transaction—zero `Loans`, zero `LoanItems`, and zero `Copies.Status` changes persist.

## Verification

- **Build**: `dotnet build UniversityLibrary.sln --no-restore` (`0 Warning(s), 0 Error(s)`)
- **Migrations**: `No changes have been made to the model since the last migration.` (`18` tables unchanged)
- **Tests**: **`175 / 175` passed** (`8` new unit tests + `6` new PostgreSQL 16 integration/concurrency tests alongside all `161` Prompt 1–7 tests)
