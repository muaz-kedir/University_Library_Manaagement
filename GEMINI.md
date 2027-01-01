# GEMINI.md — University Library Management System (ULMS)

Persistent, authoritative project memory synthesizing **all four baseline artifacts** for Haramaya University's **University Library Management System (Baseline v2.0, Course: Event-Driven Programming, Dept. of Software Engineering)**:

1. **Architecture**: [Architecture-University-Library-Management-System.pdf](file:///home/muazkedir/Desktop/University_Library_Manaagement/Architecture-University-Library-Management-System.pdf) (5 pages)
2. **Mini-SRS**: [Mini-SRS-University-Library-Management-System-with-Cover.pdf](file:///home/muazkedir/Desktop/University_Library_Manaagement/Mini-SRS-University-Library-Management-System-with-Cover.pdf) (13 pages — `RACR v1.0`, Dec 9, 2026)
3. **Logical Schema & Data Dictionary (+ Technical Corrections Addendum)**: [University_Library_Logical_Schema_Revised_Final (1).pdf](file:///home/muazkedir/Desktop/University_Library_Manaagement/University_Library_Logical_Schema_Revised_Final%20(1).pdf) (20 pages — **pages 17–20 supersede specific definitions on pages 2–16**)
4. **Figma UI/UX Prototype**: [University Library Management System – UI/UX Design](https://www.figma.com/proto/sxS8jUavhYKDrnyyofzmsX/University-Library-Management-System-%E2%80%93-UI-UX-Design?node-id=298-420&starting-point-node-id=298%3A420&page-id=1%3A15&scaling=min-zoom&content-scaling=fixed&show-proto-sidebar=1&t=6Q3uNd5lPXZ6eZfk-1) (`sxS8jUavhYKDrnyyofzmsX`, portal + 9 pages + 15 sidebar flows)

- **Institution**: Haramaya University — College of Computing and Informatics, Dept. of Software Engineering (`Haramaya, Ethiopia`)
- **Instructor**: Gizachew Belayneh · **Group**: Muaz Kedir (`0784/15`), Semeriya Seid (`0923/15`), Amar Jemil (`0146/15`), Fadil Ahmed (`0398/15`), Ezadin Lalega (`0396/15`)
- **Time Zone**: `Africa/Addis_Ababa` (`EAT`, UTC+3) via `IClock`; DB timestamps stored in UTC (`SYSUTCDATETIME()`), calendar due dates & background jobs evaluated in library local time.
- **Knowledge Graph**: `graphify-out/` (see `## graphify` at the bottom of this file)

---

## 1. Tech Stack & System Architecture

**Three-tier modular monolith** serving **one central library** with **staff-only authentication**:

| Layer | Technology | Responsibility | Primary Rules Enforced |
|---|---|---|---|
| **Presentation** | React SPA, React Router (role-based menus), Axios + JWT in `Authorization` header, Vite | Public Catalog + Staff Platform; USB barcode scanner acts as keyboard input; UX validation only (never trusted) | UX mirrors BRs; zero trust |
| **API / Controllers** | ASP.NET Core Web API (`.NET 8`, Kestrel) | Routing, JWT auth, role policies (`HTTP 401`/`403`), DTO mapping, HTTP codes (`400`/`401`/`403`/`404`), global exception handler, Swagger (dev only), Serilog | `BR-26`, `BR-27`, `BR-30`, `BR-31`, `BR-37` |
| **Application Services** | C# services, FluentValidation | Business rules, **one DB transaction per workflow**, queue allocation, status history, due-date calculation | `BR-01`–`BR-08`, `BR-11`–`BR-15`, `BR-17`–`BR-25`, `BR-28`, `BR-32`, `BR-34` |
| **Data Access** | EF Core 8 (`Npgsql.EntityFrameworkCore.PostgreSQL`), PostgreSQL (`UniversityLibraryDB`, 18 tables, 3NF) | Entity mapping, Fluent API constraints, **partial unique indexes**, migrations, seed data, enums stored as strings | `BR-05`, `BR-09`, `BR-10`, `BR-16`, `BR-33`, `BR-36`, UNIQUE & CHECK constraints |
| **Background Jobs** | `BackgroundService`, `PeriodicTimer` (inside API host) | Daily overdue check (`OverdueProcessingJob`), hourly hold expiry (`ReservationExpiryJob`), email retries (idempotent, concurrency-safe) | `BR-19`, `BR-24`, `BR-25`, `BR-35` |
| **Integration** | MailKit `4.18.2` SMTP via `IEmailSender` (port `587` StartTLS / `465` SslOnConnect) | Sends approved notification types outside DB locks; persists delivery outcomes; max 3 attempts per record; startup options validation | `BR-25` |

### Implemented Solution Structure (4-Project Layered MVC)
```text
UniversityLibrary.sln
Library.Domain/                 # Core Model (zero project dependencies)
  Constants/DomainConstants.cs  # Check-constraint-aligned string constants
  Entities/                     # 18 classes, one per PostgreSQL table
  Enums/
  Exceptions/DomainException.cs
Library.Application/            # Workflows, contracts, DTOs, validators (deps: Domain)
  Common/PagedResult.cs         # Reusable pagination envelope
  DTOs/                         # Request / Response / Public DTOs (future modules)
  Exceptions/                   # AppException, NotFound, Conflict, Forbidden, UnauthorizedApp, RequestValidation
  Interfaces/                   # IClock, IEmailSender, IPasswordHasher
  Services/ Validators/
  DependencyInjection.cs        # AddApplication() -> FluentValidation assembly scan
Library.Infrastructure/         # EF Core 8 + Npgsql + external services (deps: Application, Domain)
  BackgroundJobs/               # Reserved for OverdueJob & ReservationExpiryJob
  Data/                         # LibraryDbContext (schema: public), DesignTimeDbContextFactory,
                                # Configurations/ (18), Seed/DatabaseSeeder, Migrations/ (InitialCreate)
  Repositories/
  Services/                     # SystemClock (Africa/Addis_Ababa), BCryptPasswordHasher
  DependencyInjection.cs        # AddInfrastructure(config) -> Npgsql + HealthChecks
Library.Api/                    # HTTP host & Controller layer (deps: Application, Infrastructure)
  Controllers/                  # ApiControllerBase (/api/v1/[controller]), HealthController (/health)
  Extensions/                   # JwtOptions, CorsOptions, AuthorizationPolicies, PresentationServiceCollectionExtensions
  Filters/                      # FluentValidationFilter (auto 400 ValidationProblemDetails)
  Middleware/                   # CorrelationIdMiddleware (X-Correlation-Id), GlobalExceptionHandler (IExceptionHandler)
  Properties/launchSettings.json
  Program.cs                    # Serilog bootstrap + AddApplication/AddInfrastructure/AddPresentation
  appsettings.json / appsettings.Development.json
Library.Tests/                  # xUnit (37 passing tests)
  Fixtures/ApiFoundationFactory.cs
  Unit/                         # ArchitectureDependencyTests (4), FoundationUnitTests (11)
  Integration/                  # PostgreSqlTestFixture, DatabaseSchemaIntegrationTests (16), ApiFoundationIntegrationTests (6)
frontend/                       # React View layer placeholder (components, pages, services, hooks, contexts)
docs/architecture/ & docs/database/
docker-compose.yml              # postgres:16-alpine (host port 5434 -> 5432, env-driven password)
.env.example                    # Safe configuration template (zero real secrets)
```

### Deployment View (Single-Server)
- **Host**: Windows Server or Ubuntu (development: `dotnet run` + Vite dev server + SQL Server Express + Swagger).
- **Web Server**: IIS or Nginx serving static React production build; reverse proxy `/api/*` → Kestrel (`HTTP localhost`); TLS cert, `HTTPS 443` only.
- **Database**: PostgreSQL 16 (`UniversityLibraryDB`, 18 tables, `public` schema; local Docker port `5434` mapped to container `5432` to avoid colliding with existing `5432`/`5433` services), EF Core migrations (`Npgsql.EntityFrameworkCore.PostgreSQL 8.0.11`), nightly full backups, dedicated least-privilege role (**no superuser in prod**).
- *(Migration Note)*: Migrated from original SQL Server baseline PDF to **PostgreSQL exclusively** per project directive. Type mappings: `INT IDENTITY`→`INTEGER GENERATED BY DEFAULT AS IDENTITY`, `NVARCHAR(n)`→`VARCHAR(n)`, `BIT`→`BOOLEAN`, `TINYINT`→`SMALLINT` + `CHECK BETWEEN 0 AND 255`, `DATETIME2`→`TIMESTAMPTZ` (default `CURRENT_TIMESTAMP`), `DATE`→`DATE`, SQL Server filtered unique indexes→PostgreSQL partial unique indexes.
- **Email**: External SMTP server on `port 587 (TLS)`.
- **Secrets**: `user-secrets` in dev / environment variables in prod (**never committed to git**). Passwords hashed with **BCrypt**. Swagger **off** in production.

### Key Architecture Decisions
- **Modular monolith**: one deployable API with clear modules (right size for one library).
- **Stateless JWT auth**: only staff log in; registered members are **records, not accounts**.
- **Database as final concurrency referee**: filtered unique indexes prevent double-borrowing or double-allocating the same copy; service catches violation, rolls back, returns clear error.
- **Separate public controller & DTO set** (`Public/`): guarantees `ShelfLocation`, `CopyId`, `Barcode`, and member data never leak (`BR-30`).
- **Derived values are calculated, NOT stored**: copy counts, public availability status, queue position, open-loan overdue days, receipts, and all 6 reports.
- **Intentionally persisted point-in-time values**: `LoanItems.DueDate`, `Reservations.CollectionDeadline`, `LoanItems.OverdueDays` (written once on close), and `CopyResolutions.CopyStatusBefore`.

---

## 2. Backend Modules & REST API Endpoints

| Module | Caller | Stories | Endpoints | Tables Owned |
|---|---|---|---|---|
| **Auth & Staff** | Staff / Manager (`/staff`) | `US-01`, `US-02` | `POST /api/auth/login`, logout; CRUD `/api/staff` (Manager) | `Roles`, `StaffUsers` |
| **Configuration** | **Manager only** | `US-03`, `US-04` | `/api/resource-types`, `/api/subject-categories`, `/api/member-categories`, `/api/settings/collection-period` | `ResourceTypes`, `SubjectCategories`, `MemberCategories`, `LibrarySettings` |
| **Public Catalog** | **Public (no login)** | `US-05` | `GET /api/public/resources` (search, filters, paging=10), `GET /api/public/resources/{id}` | `Resources`, `Authors`, `ResourceAuthors`, `Copies` (read-only) |
| **Resources & Copies** | Staff (DELETE = Manager) | `US-06`, `US-07`, `US-08` | `/api/resources`, `/api/resources/{id}/copies`, Archive (Staff), `DELETE` (Manager) | `Resources`, `Authors`, `ResourceAuthors`, `Copies` |
| **Members** | Staff (Deact./React. = Manager) | `US-09`, `US-10` | `/api/members`, `PUT /api/members/{id}/status` | `Members`, `MemberStatusHistory` |
| **Circulation** | Staff | `US-11`, `US-12`, `US-13` | `POST /api/loans` (multi-copy), `POST /api/loans/{id}/renewals`, `POST /api/returns` | `Loans`, `LoanItems`, `RenewalRequests`, `Copies` |
| **Resolutions** | **Manager only** | `US-14` | `GET /api/resolutions/pending`, `POST /api/resolutions` (Repair/Replace/Write-off) | `CopyResolutions`, `Copies` |
| **Reservations** | Staff (Period = Manager) | `US-15`, `US-16` | `POST /api/reservations`, cancel, `POST /api/reservations/{id}/collect` | `Reservations`, `Copies`, `LibrarySettings` |
| **Overdue & Notifications** | Staff + Jobs | `US-16`, `US-17` | `GET /api/overdue` (sort/filter), daily overdue job, hourly expiry job | `EmailNotifications`, `LoanItems`, `Reservations` |
| **Reports** | **Manager only** | `US-18` | `GET /api/reports/{inventory, members, circulation, reservations, overdue, resolutions}` | Read-only across all tables |

**Cross-module dependencies**:
1. `Circulation → Resolutions`: copy returned `Damaged` or `Lost/Missing` appears in Manager's pending resolution queue.
2. `Circulation → Reservations`: copy returned `Good` when a waiting queue exists allocates to the first `Active` member (`Copies.Status = 'Reserved'`).
3. `Reservations → Overdue & Notifications`: allocation and expiry enqueue `HoldAvailable` and `HoldExpired` emails.
4. `Reports`: read-only aggregations over all tables.

### Required Atomic Transaction Boundaries
Every multi-table workflow runs inside **one SQL Server transaction** (full rollback on any failure):
1. **Checkout (`US-11`)**: validate member, category, copies, limits, no overdue → insert `Loans` + `LoanItems` → set `Copies.Status = 'Borrowed'`.
2. **Return (`US-13`)**: close `LoanItems` (set `ReturnedAt`, `ReturnCondition`, `ReturnNote`, `OverdueDays`) → update `Copies.Status` → allocate next waiting member (if `Good` + queue exists).
3. **Reservation Allocation / Expiry (`US-16`)**: update `Reservations` + `Copies` + insert `EmailNotifications` (`HoldAvailable` or `HoldExpired`); expiry allocates next eligible member or resets copy to `Available`.
4. **Member Status Change (`US-10`)**: serialize open-loan check → update `Members.Status` + insert exactly one `MemberStatusHistory` row.
5. **Renewal (`US-12`)**: update `LoanItems` (`DueDate`, `RenewalCount`) + insert `RenewalRequests` (`Approved` or `Rejected` with reason).
6. **Copy Resolution (`US-14`)**: validate current `Copies.Status` → insert `CopyResolutions` → update/archive original copy (and register new copy for same `ResourceId` on `Replace`).

---

## 3. Scope, Roles & Out-of-Scope

### User Classes & RBAC
| Class | DB Role | Login | Capabilities / Restrictions |
|---|---|---|---|
| **Public User** | — | No | Search/filter non-archived catalog, view details & `Available`/`Not available`. No private fields (`BR-30`). |
| **Registered Library Member** | — (record in `Members`) | **Never** | Served by staff at desk; receives receipts & emails. Default categories: `Students`, `Academic Staff`, `Administrative Staff` (University ID); `Researchers`, `Visiting Scholars`, `External Members` (National ID). |
| **Library Assistant** | `'Assistant'` | Yes (JWT) | Resources & copies (incl. Archive), members & Suspend/Lift suspension, borrow/renew/return/condition recording, reservations/cancel/collect, overdue list & email history. **HTTP 403** on: `/api/staff`, classification/category/collection-period config, permanent resource DELETE, member Deactivate/Reactivate, Damaged/Lost resolution, all 6 Reports. |
| **Library Manager** | `'Manager'` | Yes (JWT) | Everything Assistant can do **plus** all Manager-only operations above. Last active Manager **cannot** be deactivated or demoted (`BR-26`). |

### In-Scope Functions (`F-01` to `F-16`)
`F-01` Staff auth/RBAC (`US-01`) · `F-02` Staff accounts (`US-02`) · `F-03` Config types/subjects/member categories/collection period (`US-03`, `US-04`) · `F-04` Public catalog (`US-05`) · `F-05` Resource management (`US-06`) · `F-06` Copy management (`US-07`) · `F-07` Archive & Manager delete (`US-08`) · `F-08` Member registration/update (`US-09`) · `F-09` Member status & audit history (`US-10`) · `F-10` Multi-copy borrowing (`US-11`) · `F-11` Renewals (`US-12`) · `F-12` Returns & condition (`US-13`) · `F-13` Damaged/lost resolutions (`US-14`) · `F-14` Reservations/allocation/expiry/collection (`US-15`, `US-16`) · `F-15` Overdue detection & emails (`US-17`, `US-16`) · `F-16` Oversight reports (`US-18`).

### Explicitly Out-of-Scope (Do NOT Build)
- Online borrowing, self-service reservation/renewal, or member self-registration/login
- Overdue fines, penalties, or payment gateway integration
- Digital resource downloads, e-book streaming, or electronic lending
- Multi-branch library support, native mobile apps, or AI recommendations
- SMS or push notifications (**email only**), PDF/Excel report export, bulk data import
- Hardware-specific barcode scanner drivers (USB scanner operates purely as keyboard input)

---

## 4. Complete Business Rules Reference (`BR-01` to `BR-37`)

| ID | Rule Summary | Key Enforcement |
|---|---|---|
| `BR-01` | Only registered members may borrow/reserve (registered once by staff) | `NOT NULL` FK `Loans.MemberId`, `Reservations.MemberId` |
| `BR-02` | University ID categories require unique University ID | `IdType='University'`, composite `UX_Members_IdType_IdNumber` |
| `BR-03` | National ID categories require unique National ID; valid email required | `IdType='National'`, `UX_Members_IdType_IdNumber`, `Email NOT NULL` |
| `BR-04` | Category defines max loans, loan days, max renewals, renewal eligibility; changes apply to **subsequent** transactions only | Stored in `MemberCategories`; `DueDate` persisted on checkout |
| `BR-05` | Member status ∈ `{Active, Suspended, Inactive}`; default `Active` | `Members.Status` CHECK |
| `BR-06` | Only `Active` members may borrow, renew, or reserve | Checked by services |
| `BR-07` | Member with unreturned loans (`LoanItems.Status <> 'Closed'`) cannot become `Suspended` or `Inactive` | Serialized check in member service |
| `BR-08` | Suspend/unsuspend: Staff; deactivate/reactivate: Manager only (403); every change logged with actor, date, reason | `MemberStatusHistory` in same txn |
| `BR-09` | Unique system-generated `CopyId`, default `Available`; counts derived from 6 statuses | `Copies.CopyId IDENTITY`, CHECK 6 values |
| `BR-10` | Barcode optional; unique when non-NULL (`"Barcode already assigned to copy {ID}"`) | Filtered unique index on `Copies.Barcode` |
| `BR-11` | Only `Available` copies may be borrowed | Service check + filtered unique index on open `LoanItems.CopyId` |
| `BR-12` | Open loans + selected copies ≤ `MemberCategories.MaxLoans` | Service txn + lock |
| `BR-13` | `DueDate = checkout date + LoanDurationDays` (calendar days); receipt generated (incl. collected reservations) | Persisted on `LoanItems` |
| `BR-14` | Renewal requires: Active & not Overdue, `RenewalCount < MaxRenewals`, `RenewalAllowed=1`, member Active & no overdue loan; extends from current `DueDate` | Logged in `RenewalRequests` |
| `BR-15` | Renewal blocked if another member is `Waiting` for same resource (`"Resource has pending reservations"`) | Recorded as `Rejected` in `RenewalRequests` |
| `BR-16` | Reservation only for Active member when 0 copies are `Available`; max 1 active (`Waiting`/`Allocated`) per member+resource | Filtered unique index `(ResourceId, MemberId)` |
| `BR-17` | FIFO queue by `CreatedAt ASC, ReservationId ASC`; allocation skips non-`Active` members without changing queue order | Serialized per resource |
| `BR-18` | Collection period set by Manager (default `24h`, min `1h`); starts at allocation | `LibrarySettings.CollectionPeriodHours`; `CollectionDeadline` persisted |
| `BR-19` | Uncollected hold expires after deadline; emails member; allocates next eligible or sets copy `Available` | Hourly `ReservationExpiryJob` (one txn) |
| `BR-20` | `Good` return closes loan and sets copy `Available` (or `Reserved` if queue exists) | Single txn |
| `BR-21` | `Damaged` / `Lost/Missing` sets copy `Damaged` / `Lost`; unavailable until Manager resolves | Service + status CHECK |
| `BR-22` | Return condition (`Good`, `Damaged`, `Lost/Missing`) recorded on every return (or Lost while on loan); note required if non-Good | `LoanItems` CHECK; rows never deleted |
| `BR-23` | **Manager only** resolves Damaged/Lost: `Repair` (Damaged→Available), `Replace` (Lost→Archived + new copy), `Write-off` (→Archived) | `CopyResolutions` CHECK + 403 |
| `BR-24` | Past-due unreturned loan marked `Overdue`; open overdue days = `today - DueDate`; saved to `OverdueDays` on close; **no fines** | Daily `OverdueJob` |
| `BR-25` | Overdue email on **day 1 and every 3 days** while overdue; stops on close/Lost; **max 3 delivery attempts** per notification | `EmailNotifications` + `ReminderDate` idempotency |
| `BR-26` | Staff account CRUD/role/reset/deactivate **Manager only** (403); deactivated cannot log in; last active Manager protected | API + `StaffUsers.AccountStatus` |
| `BR-27` | Permanent deletion of resources **Manager only** (403) | API role policy |
| `BR-28` | Archive resource only with 0 open `LoanItems` and 0 `Waiting`/`Allocated` `Reservations` | Service check |
| `BR-29` | Public catalog shows `Resources.Status = 'Active'` only; archived direct link → `"Resource not found"` | Public query filter |
| `BR-30` | Public API never returns member data, `ShelfLocation`, `CopyId`, or `Barcode` | Dedicated `Dtos/Public/` |
| `BR-31` | Passwords hashed (BCrypt), JWT tokens, server-side auth & role checks on every protected endpoint; no secrets in git | Middleware + secrets config |
| `BR-32` | Member with any `Overdue` loan cannot borrow or renew until returned | Service check |
| `BR-33` | Permanent deletion allowed only for archived resources with **no** loan/reservation history | Service check + non-cascading FKs |
| `BR-34` | Public availability: `"Available"` if ≥1 copy has `Status='Available'`; else `"Not available"` | Calculated |
| `BR-35` | Daily overdue check + hourly reservation-expiry check run as idempotent hosted jobs in `Africa/Addis_Ababa` | `OverdueJob`, `ReservationExpiryJob` |
| `BR-36` | Config validation: names non-empty & unique; `MaxLoans ≥ 1`, `LoanDurationDays ≥ 1`, `MaxRenewals ≥ 0`, `CollectionPeriodHours ≥ 1` | CHECK + FluentValidation |
| `BR-37` | All 6 oversight reports are **Manager only** (403 for Assistant) | API role policy |

---

## 5. SQL Server Logical Schema (18 Tables, 3NF — Including Technical Corrections Addendum)

All PKs are `INT IDENTITY` unless noted (`LibrarySettings.SettingId = 1`). All timestamps default to `SYSUTCDATETIME()` (`DATETIME2`).

### Access & Settings (3 tables)
1. **`Roles`**: `RoleId PK`, `RoleName NVARCHAR(30) UQ CHECK IN ('Manager','Assistant')`
2. **`StaffUsers`**: `StaffId PK`, `FullName NVARCHAR(100)`, `Username NVARCHAR(50) UQ`, `Email NVARCHAR(150)`, `PasswordHash NVARCHAR(255)`, `RoleId FK(Roles)`, `AccountStatus NVARCHAR(20) DEFAULT 'Active' CHECK IN ('Active','Inactive')`, `CreatedAt DATETIME2`
3. **`LibrarySettings`**: `SettingId INT PK CHECK(=1)`, **`CollectionPeriodHours`** `INT NOT NULL DEFAULT 24 CHECK(>=1)` *(exact column name per Addendum 2.6)*, `UpdatedBy FK(StaffUsers) NULL`, `UpdatedAt DATETIME2`

### Catalog (6 tables)
4. **`ResourceTypes`**: `ResourceTypeId PK`, `TypeName NVARCHAR(50) UQ`, `IsActive BIT DEFAULT 1`
5. **`SubjectCategories`**: `SubjectCategoryId PK`, `SubjectName NVARCHAR(80) UQ`, `IsActive BIT DEFAULT 1`
6. **`Authors`**: `AuthorId PK`, `FullName NVARCHAR(150)`
7. **`Resources`**: `ResourceId PK`, `Title NVARCHAR(250)`, `ResourceTypeId FK`, `SubjectCategoryId FK`, `PublicationYear INT CHECK(1000..9999)`, `Publisher NVARCHAR(150) NULL`, `IsbnIssn NVARCHAR(20) NULL`, `ShelfLocation NVARCHAR(50) NULL` *(staff-only)*, `CoverImagePath NVARCHAR(260) NULL` *(JPG/PNG < 2 MB)*, `Status NVARCHAR(20) DEFAULT 'Active' CHECK IN ('Active','Archived')`, `ArchivedAt DATETIME2 NULL` *(required when Archived)*, `CreatedAt`, `UpdatedAt`
8. **`ResourceAuthors`**: `ResourceAuthorId PK`, `ResourceId FK ON DELETE CASCADE`, `AuthorId FK`, `AuthorOrder TINYINT DEFAULT 1`
   - Constraints: `UQ (ResourceId, AuthorId)` + *(Addendum 2.2)* **`UX_ResourceAuthors_Resource_AuthorOrder (ResourceId, AuthorOrder)`**
9. **`Copies`**: `CopyId PK`, `ResourceId FK ON DELETE CASCADE`, `Barcode NVARCHAR(50) NULL`, `Status NVARCHAR(20) DEFAULT 'Available' CHECK IN ('Available','Borrowed','Reserved','Damaged','Lost','Archived')`, `Notes NVARCHAR(300) NULL`, `CreatedAt`
   - Filtered Unique Index: `WHERE Barcode IS NOT NULL`

### Members (3 tables)
10. **`MemberCategories`**: `MemberCategoryId PK`, `CategoryName NVARCHAR(50) UQ`, `IdType NVARCHAR(20) CHECK IN ('University','National')`, `MaxLoans INT CHECK(>=1)`, `LoanDurationDays INT CHECK(>=1)`, `MaxRenewals INT CHECK(>=0)`, `RenewalAllowed BIT DEFAULT 1`
11. **`Members`**: `MemberId PK`, **`IdType NVARCHAR(20) NOT NULL CHECK IN ('University','National')`** *(Addendum 2.1)*, `IdNumber NVARCHAR(30) NOT NULL` *(read-only)*, `FullName NVARCHAR(100)`, `MemberCategoryId FK`, `Email NVARCHAR(150) NOT NULL`, `Phone NVARCHAR(20) NOT NULL`, `Status NVARCHAR(20) DEFAULT 'Active' CHECK IN ('Active','Suspended','Inactive')`, `RegisteredAt`
    - *(Addendum 2.1 — replaces global UQ on IdNumber)*: **`UX_Members_IdType_IdNumber ON Members (IdType, IdNumber)`**; verify `Members.IdType = MemberCategories.IdType` on registration!
12. **`MemberStatusHistory`**: `HistoryId PK`, `MemberId FK`, `OldStatus`, `NewStatus CHECK(NewStatus <> OldStatus)` (both in `Active/Suspended/Inactive`), `Reason NVARCHAR(300) NOT NULL`, `ChangedBy FK(StaffUsers)`, `ChangedAt`

### Circulation & Follow-up (6 tables)
13. **`Loans`**: `LoanId PK` *(also receipt number)*, `MemberId FK`, `CheckedOutBy FK(StaffUsers)`, `CheckoutAt`
14. **`LoanItems`**: `LoanItemId PK`, `LoanId FK`, `CopyId FK`, `DueDate DATE NOT NULL`, `RenewalCount INT DEFAULT 0 CHECK(>=0)`, `Status NVARCHAR(20) DEFAULT 'Active' CHECK IN ('Active','Overdue','Closed')`, `ReturnedAt DATETIME2 NULL`, `OverdueDays INT NULL CHECK(>=0)`, `ReturnCondition NVARCHAR(20) NULL CHECK IN ('Good','Damaged','Lost/Missing')`, `ReturnNote NVARCHAR(300) NULL` *(required for Damaged/Lost/Missing)*, `ReturnedBy FK(StaffUsers) NULL`
    - Filtered Unique Index: `CopyId WHERE Status <> 'Closed'`
    - Lifecycle CHECK: `Status='Closed'` requires `ReturnedAt`, `ReturnCondition`, `OverdueDays` NOT NULL; otherwise all 3 NULL.
15. **`RenewalRequests`**: `RenewalId PK`, `LoanItemId FK`, `RequestedAt`, `Decision NVARCHAR(20) CHECK IN ('Approved','Rejected')`, `RejectionReason NVARCHAR(200) NULL` *(required if Rejected)*, `OldDueDate DATE`, `NewDueDate DATE NULL` *(required if Approved)*, `ProcessedBy FK(StaffUsers)`
16. **`Reservations`**: `ReservationId PK`, `ResourceId FK`, `MemberId FK`, `CreatedBy FK(StaffUsers)`, `CreatedAt`, `Status NVARCHAR(20) DEFAULT 'Waiting' CHECK IN ('Waiting','Allocated','Collected','Expired','Cancelled')`, `AllocatedCopyId FK(Copies) NULL`, `AllocatedAt DATETIME2 NULL`, `CollectionDeadline DATETIME2 NULL CHECK(> AllocatedAt)`, `LoanItemId FK(LoanItems) NULL`, `CancelReason NVARCHAR(200) NULL`, `ClosedAt DATETIME2 NULL`
    - Filtered Unique Indexes: `(ResourceId, MemberId) WHERE Status IN ('Waiting','Allocated')`, *(Addendum 2.3)* **`UX_Reservations_LoanItemId WHERE LoanItemId IS NOT NULL`**, **`UX_Reservations_AllocatedCopyId WHERE Status='Allocated' AND AllocatedCopyId IS NOT NULL`**.
    - Status-dependent nullability: `Waiting` (no alloc/deadline/loan/closed); `Allocated` (alloc + allocAt + deadline required, no loan/closed); `Collected` (loan + closed required); `Expired` (closed, no loan); `Cancelled` (closed + reason, no loan).
17. **`CopyResolutions`**: `ResolutionId PK`, `CopyId FK(Copies)`, `CopyStatusBefore NVARCHAR(20) CHECK IN ('Damaged','Lost')`, `Decision NVARCHAR(20) CHECK IN ('Repair','Replace','Write-off')`, `Reason NVARCHAR(300) NOT NULL`, `ReplacementCopyId FK(Copies) NULL`, `ResolvedBy FK(StaffUsers)`, `ResolvedAt`
    - CHECKs: `Repair` only if `Damaged`; `Replace` only if `Lost` (and requires `ReplacementCopyId`, otherwise NULL).
    - *(Addendum 2.4)*: **`UX_CopyResolutions_ReplacementCopyId WHERE ReplacementCopyId IS NOT NULL`**.
18. **`EmailNotifications`**: `EmailId PK`, `MemberId FK`, `Type NVARCHAR(30) CHECK IN ('OverdueReminder','HoldAvailable','HoldExpired')`, `LoanItemId FK(LoanItems) NULL`, `ReservationId FK(Reservations) NULL`, **`ReminderDate DATE NULL`** *(Addendum 2.5)*, `Status NVARCHAR(20) DEFAULT 'Pending' CHECK IN ('Pending','Sent','Failed')`, `AttemptCount INT DEFAULT 0 CHECK(0..3)`, `LastError NVARCHAR(300) NULL`, `CreatedAt`, `SentAt DATETIME2 NULL`
    - *(Addendum 2.5 — supersedes original CHECK)*: **`CK_EmailNotifications_Target`** (mutually exclusive: `OverdueReminder` → `LoanItemId` ONLY; `HoldAvailable`/`HoldExpired` → `ReservationId` ONLY), **`CK_EmailNotifications_AttemptCount (0..3)`**, **`UX_EmailNotifications_OverdueReminderDate (LoanItemId, ReminderDate) WHERE Type='OverdueReminder' AND ReminderDate IS NOT NULL`**, **`UX_EmailNotifications_HoldType (ReservationId, Type) WHERE Type IN ('HoldAvailable','HoldExpired')`**.

---

## 6. Visual Design System & UI/UX Spec (from Figma Prototype)

### 6.1 Exact Sampled Color Palette

| Token Role | Hex | Usage |
|---|---|---|
| **Brand Primary** | `#174A38` | Left sidebar, primary CTAs, Auth split panel, hero banners, active links, active pagination |
| **Brand Tint / Soft Sage** | `#E4EFE9` | Active nav pill, active stepper step, active segmented tab, Auth icon tile |
| **App Background** | `#F4F6F4` | Main content canvas, Public Catalog page ground |
| **Surface / Card** | `#FFFFFF` | Cards, form panels, tables, header bar, inputs, secondary buttons |
| **Border / Divider** | `#D6E0DA` | Card outlines, row dividers, topbar separator, input borders |
| **Ink Primary** | `#172720` | `H1` titles, section headings, primary table values |
| **Ink Secondary** | `#4F6258` | Body copy, subtitles, secondary actions |
| **Ink Muted** | `#78877F` | Breadcrumbs, helper text, placeholders, metadata |
| **Gold Accent Rule** | `#A67828` | Eyebrow horizontal bar on Auth left panel & Public Catalog hero |
| **Warm Cream Accent** | `#F7EEDD` | Brand book-icon tile, notification bell counter chip |

### 6.2 Semantic Status Pills

| Tone | Bg | Text | Labels |
|---|---|---|---|
| **Success** | `#E5F3EB` | `#176044` | `Available`, `Active`, `Eligible`, `Delivered` (`Sent`), `Resolved`, `All checks passed`, `Within collection period` |
| **Info** | `#E9F2FA` | `#245B8C` | `Borrowed`, `Allocated`, `Automatically allocated`, `Reservation hold available`, `Library Manager only` |
| **Warning** | `#FFF1D8` | `#795015` | `Reserved`, `Damaged`, `Suspended`, `Pending`, `Waiting`, `Overdue reminder`, `Unresolved`, countdown highlight, `Library Manager resolution` |
| **Danger** | `#FCECEF` | `#A22D3D` | `Lost`, `Overdue`, `Failed`, `Expired`, `Membership suspended/inactive`, `Loan limit reached`, `1 overdue loan`, `Waiting reservation`, `Renewal limit reached`, `Renewal blocked`, validation errors |
| **Neutral** | `#EAF0EC` | `#47584F` | `Archived`, `Inactive`, `Not available`, `Reservation hold expired`, count chips (`5 loans`, `8 emails`, `2 waiting`) |

### 6.3 Layout Shells & Prototype Screens (24 Flows)
- **Reviewer Portal** (`1:15`, `298-420`): 3×3 module launcher grid.
- **01 Auth** (`1:3`, `11-2`): 50/50 split (`#174A38` panel + white sign-in card).
- **02 Public Catalog** (`1:4`, `13-3`, `13-36`): Top bar + split hero + search bar + 4-card featured grid; search results 2-col compact grid (`10/page`).
- **03 Resource Management** (`1:6`, `17-64`, `17-149`): List + filters + `Add resource` 2-col form (JPG/PNG cover upload).
- **04 Copy Management** (`1:7`, `119-700`): Copy lookup by ID/barcode + `Scan barcode` + matching copy card.
- **05 Member Management** (`1:8`, `19-927`, `19-1158`): List (`Suspend`/`Restore` actions) + `Register member` (dynamic University/National ID field).
- **06 Circulation** (`1:9`, 10 flows):
  - Borrowing 4-step wizard (`21-31`, `21-221`)
  - Renewal 3-step wizard (`24-273`, `24-412` 7 checks, `24-550`, `24-688`)
  - Return 4-step wizard (`29-478`, `29-643`, `29-807`, `29-971`)
  - Damaged & Lost Copies Manager 3-step wizard (`31-705`)
- **07 Reservations** (`1:11`, 4 flows):
  - Workspace & FIFO Queue (`38-170`, `38-314` — 3 eligibility checks + FIFO skip)
  - Collection & Expiry Assistant view (`41-275` — `22 h 45 min left` amber countdown)
  - Collection Period Manager settings (`41-505` — default `24h`, min `1h`)
  - Collection & Loan Conversion (`45-462` — 5 search modes + ID match verification)
- **08 Overdue & Notifications** (`1:13`, `48-117`, `48-191`): Daily check banner (`08:00 EAT`), overdue loans table, email history table with type chips & `Retries` (`0/3`–`3/3`).
- **09 Reports & Config** (`1:14`, 4 flows, Manager only): 6-report hub (`107-1170`, HTTP 403 preview link), Inventory report (`107-1221`), Resource Type (`101-1033`), Subject Category (`101-1133`), Create Member Category (`105-571`).

**Staff Shell**: fixed `#174A38` sidebar (`Dashboard`, `Catalog`, `Members`, `Circulation`, `Reservations`, Manager-only `Administration` + `Log out`) + white top utility bar (`Workspace > Section`, notification bell `#F7EEDD` chip, user pill) + `#F4F6F4` canvas. Recurring patterns: horizontal numbered stepper wizards, 68/32 two-column forms, segmented pill tabs, inline red validation, alert banners, count chips, numeric pagination.

---

## 7. Cross-Document Alignment Notes (Discrepancies Resolved)

| Topic | Figma Prototype | Mini-SRS / Schema (Authoritative) | Action During Build |
|---|---|---|---|
| **Member `Email` & `Phone`** | Marked *"Optional details"* | `NOT NULL` in `Members` (`BR-03` requires valid email) | **Enforce required** in API & UI |
| **ID Uniqueness** | Unique ID note | Addendum 2.1: **`UNIQUE (IdType, IdNumber)`** | Use composite index + store `Members.IdType` |
| **Return Condition** | 4 radios: `Good`, `Damaged`, `Lost`, `Missing` | CHECK IN `('Good','Damaged','Lost/Missing')` | Map Lost/Missing to `'Lost/Missing'` (and copy → `'Lost'`) |
| **Email Status / Type Labels** | `Delivered`, `Overdue reminder`, `Reservation hold available/expired` | DB enums: `Sent`, `OverdueReminder`, `HoldAvailable`, `HoldExpired` | Store DB enum, format display label in UI |
| **Staff Role Strings** | `Library Manager` / `Library Assistant` | DB `Roles.RoleName`: `'Manager'` / `'Assistant'` | Store `'Manager'`/`'Assistant'`, display full title |
| **Default Member Categories** | Samples: `Student`, `Instructor`, `Administrative staff`, `Community member` | 6 defaults: `Students`, `Academic Staff`, `Administrative Staff` (University); `Researchers`, `Visiting Scholars`, `External Members` (National) | Seed the 6 SRS defaults |
| **Extra Screens Not in Figma Sidebar** | Omitted: Staff accounts (`US-02`), Member deactivate/reactivate, Resource permanent DELETE, Auth error, Dashboard, Reports #2–#6, HTTP 403 view | Required by Mini-SRS & Architecture | Design consistently using the `#174A38` design system |

---

## 8. Implemented Backend Foundation & Current Status

> **Current git baseline**: `45b969c` (PostgreSQL 18-table DB) → `add98cf` (4-project layered MVC split) → `3bac88c` (Backend Foundation) → `e2cc5e9` (Memory sync) → `62cf507` (Prompt 3) → `45e628c` (Prompt 4) → `9b27a33` (Prompt 5) → `4d97640` (PR #1: Prompt 6) → `5aafb7c` (PR #2: Prompt 7) → `386dac8` (`ApiFoundationFactory` fix) → `bea6fe0` (PR #3: Prompt 8) → `05dd6ce` (PR #4: Prompt 9) → `a121418` (PR #5: Prompt 9 audit fixes) → `85ecbc3` (PR #6: Prompt 10 merged) → **Prompt 10 post-audit corrections on branch `fix/prompt-10-return-audit`**.

- **Database (Verified Live on PostgreSQL 16, `localhost:5434`)**: 18 tables (`public` schema), 18 PKs, 28 FKs (`2` `CASCADE` + `26` `NO ACTION`), 8 partial unique indexes, 41 CHECK constraints (incl. `CK_ResourceAuthors_AuthorOrder 0..255`), migration `20261220213406_InitialCreate` (zero model drift — **no migration needed for Prompts 3–10**), idempotent `DatabaseSeeder` (`Roles=2`, `ResourceTypes=4`, `SubjectCategories=8`, `MemberCategories=6`, `LibrarySettings=1`, `StaffUsers=0`).
- **Dependency Injection**: `AddApplication()`, `AddInfrastructure(configuration)`, `AddPresentation(configuration, environment)` wired in `Library.Api/Program.cs` (with `RouteOptions.LowercaseUrls = true` and Serilog `preserveStaticLogger: true`).
- **Exception Handling & Correlation**: `CorrelationIdMiddleware` (`X-Correlation-Id` → Serilog `LogContext`) + `GlobalExceptionHandler` (`IExceptionHandler`, explicit `application/problem+json`, maps `400`/`401`/`403`/`404`/`409`/`500` + PostgreSQL `23505`/`23503`/`23514`/`23502` without leaking SQL, passwords, or stack traces).
- **Validation**: `FluentValidation 11.11.0` auto-registered in `AddApplication()`, executed globally by `FluentValidationFilter`; model-binding errors normalized to `400 ValidationProblemDetails`.
- **Logging**: `Serilog.AspNetCore 8.0.3` structured console + request logging with `CorrelationId`.
- **Swagger / OpenAPI**: `Swashbuckle.AspNetCore 6.9.0`, title `University Library Management System API` (`v1`), XML docs enabled, JWT Bearer scheme defined via `AuthorizeOperationFilter` (lock icon only on `[Authorize]` endpoints; login stays anonymous), **disabled in Production** by default (`Swagger:Enabled=false`).
- **JWT & Authorization**: `JwtOptions` / `JwtTokenSettings` (`Issuer`, `Audience`, `SecretKey` ≥ 32 chars, `ExpirationMinutes`), `JwtTokenService` (HS256, minimal claims: `sub`/`NameIdentifier`, `Name`, `Role`, `jti`), strict `TokenValidationParameters`, `OnTokenValidated` DB active/role check (immediately revokes deactivated accounts & demoted stale tokens with `401`), policies `StaffOnly` (`Manager`, `Assistant`) and `ManagerOnly` (`Manager`).
- **Staff Authentication & Account Management (`US-01`, `US-02`, `BR-26`, `BR-31`)**:
  - `POST /api/v1/auth/login` (`AllowAnonymous`) — BCrypt verify + timing equalizer + generic `401` (`"Invalid username or password."`), returns `LoginResponseDto` (no `PasswordHash`).
  - `GET /api/v1/auth/me` (`StaffOnly`) — returns safe `StaffResponseDto` from DB.
  - `POST /api/v1/staff`, `GET /api/v1/staff`, `GET /api/v1/staff/{id}`, `PUT /api/v1/staff/{id}`, `PUT /api/v1/staff/{id}/role`, `PUT /api/v1/staff/{id}/activate`, `PUT /api/v1/staff/{id}/deactivate` (all `ManagerOnly`, `403` for Assistants).
  - **Last-active-Manager protection**: PostgreSQL transaction + `SELECT "RoleId" FROM public."Roles" WHERE "RoleName" = 'Manager' FOR UPDATE` row lock serializes concurrent deactivation/demotion requests (`409 Conflict` when count would drop to 0).
- **Configuration & Lookup Data Management (`US-03`, `US-04`, `BR-04`, `BR-18`, `BR-36`)**:
  - `GET /api/v1/settings` (`StaffOnly`), `PUT /api/v1/settings` (`ManagerOnly`, sets `UpdatedBy` from JWT `NameIdentifier` & `UpdatedAt = _clock.UtcNow`).
  - `GET /api/v1/resource-types` (`?activeOnly`), `GET /api/v1/resource-types/{id}` (`StaffOnly`); `POST`, `PUT {id}`, `PUT {id}/activate`, `PUT {id}/deactivate` (`ManagerOnly`; no `DELETE`).
  - `GET /api/v1/subject-categories` (`?activeOnly`), `GET /api/v1/subject-categories/{id}` (`StaffOnly`); `POST`, `PUT {id}`, `PUT {id}/activate`, `PUT {id}/deactivate` (`ManagerOnly`; no `DELETE`).
  - `GET /api/v1/member-categories`, `GET /api/v1/member-categories/{id}` (`StaffOnly`); `POST`, `PUT {id}` (`ManagerOnly`; no `IsActive`/deactivate/delete). Validates `BR-36` limits independently (`RenewalAllowed` and `MaxRenewals` are not cross-restricted per SRS/Schema §3.9) and blocks changing `IdType` when members already belong to the category (`409 Conflict`).
- **Public Catalog, Resources, Authors & Archive (`US-05`, `US-06`, `US-08`, `BR-28`–`BR-30`, `BR-34`, Addendum 2.2)**:
  - `GET /api/v1/catalog`, `GET /api/v1/catalog/{id}` (`AllowAnonymous`) — projects directly to `DTOs/Public/` for `Status = 'Active'` only, returns derived `AvailabilityStatus` (`"Available"`/`"Not available"`), and never exposes `ShelfLocation`, `CopyId`, `Barcode`, copy counts, member data, or staff data (`404 "Resource not found."` on archived/missing).
  - `GET/POST/PUT /api/v1/authors` (`StaffOnly`) — `Authors.FullName` is non-unique per Schema §3.5.
  - `GET/POST/PUT /api/v1/resources`, `PUT /api/v1/resources/{id}/archive`, `GET/POST/PUT /api/v1/resources/{id}/authors`, `DELETE /api/v1/resources/{id}/authors/{authorId}` (`StaffOnly` per authoritative SRS `US-06`/`US-08`). Rejects inactive lookup assignments on create or reclassification, keeps existing deactivated lookups editable, compacts `ResourceAuthors.AuthorOrder` contiguously (`1..N`) transactionally, and blocks archiving when open `LoanItems` or `Waiting`/`Allocated` `Reservations` exist (`409`). Binary cover upload remains deferred.
- **Physical Copy Management & Permanent Resource Deletion (`US-07`, `US-08`, `BR-09`, `BR-10`, `BR-11`, `BR-21`, `BR-27`, `BR-33`)**:
  - `GET /api/v1/copies` (search numeric `CopyId`, `Barcode`, or `Resource.Title`; filter `resourceId`/`status`), `GET /api/v1/copies/{id}`, `GET /api/v1/resources/{resourceId}/copies` (derived counts across all 6 statuses), `POST /api/v1/resources/{resourceId}/copies` (starts `Available`, blocked on archived resources), `PUT /api/v1/copies/{id}` (edits `Barcode` & `Notes` only; status immutable outside circulation/resolution workflows). All `StaffOnly`. Duplicate barcode returns `409` with exact SRS message `"Barcode already assigned to copy {ID}"` (including concurrent `23505` recovery). No auto barcode generator; `ShelfLocation` stays on `Resources` (read-only join on staff copy DTOs).
  - `DELETE /api/v1/resources/{id}` (`ManagerOnly`, `403` for Assistants, `204` on success) — row-locked transaction requiring `Status == 'Archived'`, zero `LoanItems`, zero `Reservations`, and zero `CopyResolutions` (`CopyId` or `ReplacementCopyId`).
- **Damaged/Lost Copy Resolution (`US-14`, `BR-21`, `BR-23`)**:
  - `GET /api/v1/copy-resolutions/pending`, `GET /api/v1/copy-resolutions/copies/{copyId}/history`, and Manager-only `POST` routes for `/repair`, `/replace`, and `/write-off`. Pending items derive from `Copies.Status IN ('Damaged','Lost')`; history includes the Manager and replacement copy details.
  - Each workflow uses a PostgreSQL transaction and row locks for the active Manager record and target copy. Repair changes Damaged→Available; Replace archives Lost and creates a new Available copy for the same resource; Write-off archives Damaged/Lost. Resolution, original status, reason, actor, and timestamp are persisted in existing `CopyResolutions`; no migration was added. Task 11 integration coverage has been added but was not run.
- **Member Management & Status Administration (`US-09`, `US-10`, `BR-01`–`BR-03`, `BR-05`, `BR-07`, `BR-08`, Addendum 2.1)**:
  - `GET/POST /api/v1/members`, `GET/PUT /api/v1/members/{id}`, `PUT /api/v1/members/{id}/suspend`, `PUT /api/v1/members/{id}/lift-suspension`, `GET /api/v1/members/{id}/status-history` (`StaffOnly`); `PUT /api/v1/members/{id}/deactivate`, `PUT /api/v1/members/{id}/reactivate` (`ManagerOnly`, `403` for Assistants).
  - Enforces composite `(IdType, IdNumber)` uniqueness (same `IdNumber` allowed across different `IdType`s; concurrent `23505` → `409`), `Members.IdType == MemberCategories.IdType`, immutable `IdType`/`IdNumber`, `Members` row-locked (`FOR UPDATE`) status transitions blocking `Suspended`/`Inactive` when open `LoanItems` (`Status <> 'Closed'`) exist, and atomic `MemberStatusHistory` insertion.
- **Borrowing & Checkout (`US-11`, `BR-01`, `BR-04`, `BR-06`, `BR-11`–`BR-13`, `BR-28`, `BR-32`)**:
  - `POST /api/v1/loans` (multi-copy by `CopyIds` and/or `Barcodes`, returns `LoanReceiptDto` where `LoanId` = receipt number), `GET /api/v1/loans`, `GET /api/v1/loans/{id}` (all `StaffOnly`).
  - Deadlock-free PostgreSQL transaction locking `Members FOR UPDATE` first, then `Copies` in ascending `CopyId` order `FOR UPDATE`; validates Active member, zero overdue (`Status='Overdue'` or `DueDate < LibraryToday`), `MaxLoans`, Active resource, and `Available` copy; sets `DueDate = LibraryToday + LoanDurationDays` (`Africa/Addis_Ababa`), creates `Loans` + `LoanItems`, sets `Copies.Status = 'Borrowed'`, backed by `UX_LoanItems_OpenCopyId`.
- **Loan Renewal & Renewal History (`US-12`, `F-11`, `BR-04`, `BR-06`, `BR-14`, `BR-15`, `BR-32`)**:
  - `POST /api/v1/loans/{loanId:int}/renewals` (records `Approved` or `Rejected` decision; returns `200 OK` with `RenewalResultDto` for both outcomes because rejections are durably persisted audit rows—clients inspect `renewal.decision`), `GET /api/v1/loans/{loanId:int}/renewals?page=1&pageSize=10` (`PagedResult<RenewalHistoryDto>`, ordered `RequestedAt DESC, RenewalId DESC`). Both `StaffOnly`; `ProcessedBy` derived strictly from validated JWT `NameIdentifier`.
  - `RenewalsController`, `IRenewalService`, `RenewalService` (reuses registered `IValidator<RenewalRequestDto>` / `IValidator<RenewalHistoryQueryDto>`, logs non-sensitive outcomes via `ILogger<RenewalService>`), `RenewalValidators`.
  - Evaluation order on approval attempts: `Member.Status == Active` → item not overdue (`Status != Overdue` & `DueDate >= LibraryToday`) → item `Status == Active` → **`Copy.Status == Borrowed`** (rejects `Damaged`/`Lost`/`Archived`/`Available`/`Reserved` with `"Physical copy is {Status}."`) → no other open overdue item (`BR-32`) → `RenewalAllowed` → `RenewalCount < MaxRenewals` → no other member `Waiting` on same `ResourceId` (`"Resource has pending reservations"`). Extends `DueDate = OldDueDate + LoanDurationDays` and increments `RenewalCount` once. Explicit `"Rejected"` requires nonblank `RejectionReason` (≤ 200 chars, trimmed) and preserves current item state (ambiguity on `Closed` historical items documented in `docs/architecture/loan-renewal-management.md`).
  - **PostgreSQL Transaction & Lock Order**: `AsNoTracking()` ownership lookup → `SELECT ... FOR UPDATE` in strict deadlock-free order: **`Members` → `Copies` → `LoanItems` → `Resources`** → fresh read + `IClock` midnight check → atomic `LoanItem` update + `RenewalRequests` insert. Cross-module contract: future Returns (`Task 10`) and Reservations (`Task 12`) must respect the same member-first lock prefix.
- **Return Processing & Copy Conditions (`US-13`, `F-12`, `BR-17`, `BR-18`, `BR-20`–`BR-25`)**:
  - `GET /api/v1/returns/open-items` (filter by `memberId`, `idType` with blank/whitespace treated as omitted, `idNumber`, `copyId`, `loanItemId`, `barcode`, `resourceTitle`; parameterized PostgreSQL `EF.Functions.ILike(..., "\\")` with `\`, `%`, `_` escaping; `Active`/`Overdue` only, sorted `LoanItemId ASC`, paginated `1–100`) and `POST /api/v1/returns` (`Good`, `Damaged`, `Lost/Missing`; note required & ≤ 300 chars for non-`Good`, blank optional note → `null`). Both `StaffOnly`; `ReturnedBy` derived from JWT `NameIdentifier`.
  - `ReturnsController`, `IReturnService`, `ReturnService` (reuses `IValidator<ReturnRequestDto>` / `IValidator<OpenReturnQueryDto>`, logs non-sensitive outcomes/retries/conflicts via `ILogger<ReturnService>`), `ReturnValidators`.
  - Returns work regardless of member status (`Suspended`/`Inactive`), preserve renewal history and existing `OverdueReminder` rows, set `OverdueDays = max(0, LibraryToday - DueDate)` once on close (no fines), and transition `Copies.Status`: `Good` → `Reserved` (if eligible `Active` waiting member exists; allocates FIFO by `CreatedAt ASC, ReservationId ASC` using `LibrarySettings.CollectionPeriodHours` and inserts `Pending` `HoldAvailable` `EmailNotification` with dedup check) or `Available`; `Damaged` → `Damaged`; `Lost/Missing` → `Lost`.
  - **PostgreSQL Transaction & Cross-Module Lock Order**: **`Members` (ASC: borrower + waiting queue recipients) → `Copies` (ASC) → `LoanItems` (ASC) → `Resources` (ASC) → `Reservations` (ASC by `ReservationId`)** `FOR UPDATE`. Rolls back read-only attempt and retries up to 5× if a new waiting member appears mid-lock (then `409 Conflict`). Future Prompt 12 (`Reservations`) must follow this exact lock prefix.
- **Email Notifications, Overdue API & Background Jobs (Task 13 stabilized, `BR-19`, `BR-24`, `BR-25`, `BR-35`, `US-17 AC3`)**: `OverdueProcessingService` runs daily (configurable `BackgroundJobs:OverdueRunHourLocal`, default `08:00 EAT`) with per-item fault isolation, marks open past-due items `Overdue`, and creates idempotent day `1, 4, 7, ...` reminders (`INSERT ... ON CONFLICT DO NOTHING`). `GET /api/v1/overdue` (`StaffOnly`, `OverdueController` + `IOverdueQueryService`) lists overdue items with derived `OverdueDays` (no fines), `MemberCategoryId` filter, `overdueDays`/`dueDate` sorting, and paging (no email/phone exposure). `NotificationDeliveryService` uses a **3-phase workflow** (PostgreSQL session `pg_try_advisory_lock` + short validation tx eagerly loading `LoanItem.Loan` → **MailKit `4.18.2` SMTP outside all DB transactions/row locks** → short outcome commit tx with 10s non-shutdown CTS), enforces the 3-attempt cap and `EAT` local deadline formatting, suppresses invalid/closed/`Lost/Missing`/renewed/mismatched targets, and isolates per-row failures. `SmtpOptionsValidator` rejects insecure plaintext SMTP and validates on startup when `Smtp:Enabled=true`. `BackgroundJobsOptions` governs `Enabled`, `RunOnStartup`, intervals, non-overlap (`SemaphoreSlim`), and bounded failure backoff; integration tests set `BackgroundJobs:Enabled=false`. Zero migrations added. See `docs/architecture/email-notifications.md`.
- **CORS**: Named policy `UlmsFrontend` driven by `Cors:AllowedOrigins` (dev: `http://localhost:5173`, `https://localhost:5173`); denies unknown origins; no `AllowAnyOrigin` + credentials.
- **Health Checks**: `GET /health` (liveness), `GET /health/live` (process), `GET /health/ready` (`AddDbContextCheck<LibraryDbContext>` against PostgreSQL).
- **Core Abstractions**: `IClock` (`SystemClock` in `Africa/Addis_Ababa`), `IEmailSender` (`SmtpEmailSender` / MailKit `4.18.2`), `INotificationService`, `IOverdueProcessingService`, `IOverdueQueryService`, `IReservationService`, `IReservationAllocationService`, `IPasswordHasher` (`BCryptPasswordHasher`), `IJwtTokenService`, `IAuthenticationService`, `IStaffManagementService`, `ILibrarySettingsService`, `IResourceTypeService`, `ISubjectCategoryService`, `IMemberCategoryService`, `IPublicCatalogService`, `IAuthorService`, `IResourceService`, `ICopyService`, `ICopyResolutionService`, `IMemberService`, `ILoanService`, `IRenewalService`, `IReturnService`, `PagedResult<T>`, `ApiControllerBase` (`/api/v1/[controller]`).
- **Reservation Management (`US-15`, `US-16`, `BR-01`, `BR-06`, `BR-13`, `BR-16`–`BR-19`, `BR-35`, stabilized)**: staff-only `ReservationsController` provides create (`Location` → `GET /{id}`), get-by-id, filtered/paged list (blank status omitted), cancellation (null-safe validator, exact SRS messages), and collection returning `CollectReservationResultDto` (`Reservation` + `LoanReceiptDto`). `ReservationAllocationService` is the sole FIFO allocator (validates `copy.ResourceId` & eligible status). `CancelAsync` and `ExpireDueAsync` follow global lock order (`Members ASC → Copies ASC → LoanItems ASC → Resources ASC → Reservations ASC` union query), retry up to 5× if queue/allocation shifts mid-lock, flush closing status before reallocation (preventing `UX_Reservations_AllocatedCopyId` `23505` collisions), and `ExpireDueAsync` isolates poison-pill failures. `LoanService.CollectReservationAsync` shares eligibility/limit helpers with `CheckoutAsync`, verifies `copy.ResourceId`, catches `23505`, and logs outcomes. Details: `docs/architecture/reservation-management.md`.
- **Tests (`330 / 330 Passed`, `0` failed, `0` skipped, `0` warnings, `0` errors on PostgreSQL 16)**: includes all Prompts 1–13 unit & PostgreSQL integration suites (zero warnings/vulnerabilities with `MailKit 4.18.2`), verified on branch `fix/prompt-12-13-integration` created from `7f4550b`. `ApiFoundationFactory` sets `DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false`, `BackgroundJobs:Enabled=false`, and `Smtp:Enabled=false` for deterministic isolated tests.
- **React Frontend (Tasks 17–24)**: The existing `/api/v1` contracts now back the staff-account, settings/lookups, member/status-history, circulation, reservation, and Manager copy-resolution screens, alongside the Task 19/20 catalog, author, public-catalog, and copies UI. Role-gated routes preserve `StaffOnly`/`ManagerOnly`; circulation eligibility, queue allocation, expiry, and copy status remain backend-authoritative. Reports & Statistics presents only live dashboard counts because detailed report endpoints are not implemented; no fabricated data, backend changes, or schema changes were added. See `frontend/README.md`.
- **Cleanliness**: Zero SQL Server or Prisma dependencies anywhere in the solution; `.env.example` provided; 3 baseline PDFs gitignored locally.

---

## graphify

This project has a knowledge graph at `graphify-out/` with god nodes, community structure, and cross-artifact relationships covering the **Architecture PDF**, **Mini-SRS PDF (`US-01`–`US-18`, `F-01`–`F-16`, `BR-01`–`BR-37`)**, **Logical Schema PDF (18 SQL tables + Technical Corrections Addendum)**, **Figma UI/UX prototype (9 modules, 24 flows, design tokens)**, and **implemented C# source code** (`Library.Domain`, `Library.Application`, `Library.Infrastructure`, `Library.Api`, `Library.Tests`).

Rules:
- **Always sync before pushing**: On every meaningful code, schema, architecture, or config change—and **always before pushing to GitHub**—update [GEMINI.md](file:///home/muazkedir/Desktop/University_Library_Manaagement/GEMINI.md) and rebuild `graphify-out/` so memory stays accurate.
- For architecture, database schema, API endpoint, business-rule, UI/UX, or codebase questions, first run `graphify query "<question>"` when `graphify-out/graph.json` exists. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. These return a scoped subgraph, usually much smaller than `GRAPH_REPORT.md` or raw grep output.
- Dirty `graphify-out/` files are expected after hooks or incremental updates; dirty graph files are not a reason to skip graphify. Only skip graphify if the task is about stale or incorrect graph output, or the user explicitly says not to use it.
- If `graphify-out/wiki/index.md` exists, use it for broad navigation instead of raw source browsing.
- Read `graphify-out/GRAPH_REPORT.md` only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code, run `graphify update .` to keep the graph current (AST-only, no API cost).
