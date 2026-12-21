# Member Management and Status Administration

Implements Prompt 7 (`US-09`, `US-10`, `BR-01`–`BR-03`, `BR-05`, `BR-07`, `BR-08`, Logical Schema §3.10–§3.11, and Technical Corrections Addendum 2.1) on branch `feat/prompt-7-member-management` (branched from `feat/prompt-6-copies-and-archiving` at `0f307e0`)—**with zero schema changes and zero new migrations**.

## Database Entities & Relationships

- **`Members`**: `MemberId` (identity PK), `IdType` (`VARCHAR(20) NOT NULL`, `CHECK IN ('University','National')`), `IdNumber` (`VARCHAR(30) NOT NULL`), `FullName` (`VARCHAR(100) NOT NULL`), `MemberCategoryId` (FK → `MemberCategories`, `RESTRICT`), `Email` (`VARCHAR(150) NOT NULL`), `Phone` (`VARCHAR(20) NOT NULL`), `Status` (`VARCHAR(20) NOT NULL DEFAULT 'Active'`, `CHECK IN ('Active','Suspended','Inactive')`), `RegisteredAt` (`TIMESTAMPTZ NOT NULL`). Composite unique index **`UX_Members_IdType_IdNumber (IdType, IdNumber)`**.
- **`MemberStatusHistory`**: `HistoryId` (identity PK), `MemberId` (FK → `Members`, `RESTRICT`), `OldStatus`, `NewStatus` (`CHECK ("NewStatus" <> "OldStatus")`), `Reason` (`VARCHAR(300) NOT NULL`), `ChangedBy` (FK → `StaffUsers`, `RESTRICT`), `ChangedAt` (`TIMESTAMPTZ NOT NULL`).
- **No member login**: Registered library members are records only—never authentication accounts (`BR-01`).

## API Endpoints (`/api/v1/members`)

| Route | Method | Policy | Transition / Behavior |
|---|---|---|---|
| `/api/v1/members` | `GET` | `StaffOnly` | Paginated search (`FullName`, `IdNumber`, `Email`, `Phone`) & filter (`memberCategoryId`, `status`) |
| `/api/v1/members/{id}` | `GET` | `StaffOnly` | Member details with category borrowing policy and derived `OpenLoansCount` |
| `/api/v1/members` | `POST` | `StaffOnly` | Register new `Active` member; verifies `IdType == MemberCategory.IdType` & composite `(IdType, IdNumber)` uniqueness |
| `/api/v1/members/{id}` | `PUT` | `StaffOnly` | Update `FullName`, `MemberCategoryId`, `Email`, `Phone` (`IdType` & `IdNumber` immutable) |
| `/api/v1/members/{id}/suspend` | `PUT` | `StaffOnly` | `Active` → `Suspended`; blocked if any unreturned `LoanItems` (`Status <> 'Closed'`) |
| `/api/v1/members/{id}/lift-suspension` | `PUT` | `StaffOnly` | `Suspended` → `Active` only (cannot reactivate `Inactive`) |
| `/api/v1/members/{id}/deactivate` | `PUT` | `ManagerOnly` | `Active` or `Suspended` → `Inactive`; blocked if any unreturned `LoanItems` |
| `/api/v1/members/{id}/reactivate` | `PUT` | `ManagerOnly` | `Inactive` → `Active` only (restores category privileges) |
| `/api/v1/members/{id}/status-history` | `GET` | `StaffOnly` | Immutable audit log ordered newest first (`ChangedAt DESC, HistoryId DESC`) |

## Key Invariants & Concurrency

1. **Composite identity uniqueness (`Addendum 2.1`, `BR-02`, `BR-03`)**: Two members may share the same `IdNumber` under different `IdType` values (`University` vs `National`), but duplicate `(IdType, IdNumber)` pairs are rejected with `409 Conflict` both on pre-check and on concurrent PostgreSQL `23505` recovery.
2. **Category/ID compatibility & immutability**: On registration, `Members.IdType` must equal `MemberCategories.IdType` (`400` otherwise). `UpdateMemberRequestDto` omits `IdType` and `IdNumber` completely, and switching to a category with a different `IdType` returns `409 Conflict`.
3. **Unreturned loan restriction & transaction serialization (`BR-07`, `BR-08`, Addendum p. 18)**: Every status transition runs inside a single PostgreSQL transaction starting with `SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE`. It verifies allowed source status, counts `LoanItems` where `Status <> 'Closed'` (for `Suspended`/`Inactive`), updates `Members.Status`, and inserts **exactly one** `MemberStatusHistory` row atomically. If history insertion fails, the entire transaction rolls back.
4. **Coordination requirement for Prompt 8 (Borrowing)**: Future checkout workflows MUST acquire the same `FOR UPDATE` row lock on `public."Members"` before verifying `Status = 'Active'` and creating loans, preventing a concurrent checkout from racing with `suspend` or `deactivate`.

## Verification

- **Build**: `dotnet build UniversityLibrary.sln --no-restore` (`0 Warning(s), 0 Error(s)`)
- **Migrations**: `No changes have been made to the model since the last migration.` (`18` tables unchanged)
- **Tests**: **`161 / 161` passed** (`23` new unit tests + `3` new PostgreSQL 16 integration tests alongside all `135` Prompt 1–6 tests)
