# Configuration and Lookup Data Management

Implements Prompt 4 (`US-03`, `US-04`, `BR-04`, `BR-18`, `BR-36`) for the four foundational configuration and lookup tables in the existing 18-table PostgreSQL 16 schema—**without any schema changes or new migrations**.

## Tables in Scope

| Table | Entity | Key Constraints & Columns | Delete / Deactivation Strategy |
|---|---|---|---|
| `LibrarySettings` | `LibrarySettings` | Singleton row (`SettingId = 1` CHECK), `CollectionPeriodHours >= 1` (default `24`), `UpdatedBy` FK → `StaffUsers` (`RESTRICT`), `UpdatedAt TIMESTAMPTZ` | Singleton update only (no create/delete) |
| `ResourceTypes` | `ResourceType` | `TypeName VARCHAR(50)` UNIQUE, `IsActive BOOLEAN DEFAULT true` | Activate/deactivate (`PUT /activate`, `PUT /deactivate`); **no DELETE** (`FK_Resources_ResourceTypes` is `RESTRICT`) |
| `SubjectCategories` | `SubjectCategory` | `SubjectName VARCHAR(80)` UNIQUE, `IsActive BOOLEAN DEFAULT true` | Activate/deactivate (`PUT /activate`, `PUT /deactivate`); **no DELETE** (`FK_Resources_SubjectCategories` is `RESTRICT`) |
| `MemberCategories` | `MemberCategory` | `CategoryName VARCHAR(50)` UNIQUE, `IdType IN ('University','National')`, `MaxLoans >= 1`, `LoanDurationDays >= 1`, `MaxRenewals >= 0`, `RenewalAllowed BOOLEAN DEFAULT true` | **No `IsActive` column** in approved schema; **no DELETE** (`FK_Members_MemberCategories` is `RESTRICT`) |

## REST API Endpoints (`/api/v1`)

| Route | Method | Policy | Description |
|---|---|---|---|
| `/api/v1/settings` | `GET` | `StaffOnly` | Read singleton library settings (`SettingId = 1`) |
| `/api/v1/settings` | `PUT` | `ManagerOnly` | Update `CollectionPeriodHours` (records `UpdatedBy` from JWT `NameIdentifier` and `UpdatedAt` UTC) |
| `/api/v1/resource-types` | `GET` | `StaffOnly` | List resource types (optional `?activeOnly=true\|false`) |
| `/api/v1/resource-types/{id}` | `GET` | `StaffOnly` | Get single resource type |
| `/api/v1/resource-types` | `POST` | `ManagerOnly` | Create active resource type |
| `/api/v1/resource-types/{id}` | `PUT` | `ManagerOnly` | Rename resource type |
| `/api/v1/resource-types/{id}/activate` | `PUT` | `ManagerOnly` | Idempotent activate |
| `/api/v1/resource-types/{id}/deactivate` | `PUT` | `ManagerOnly` | Idempotent deactivate (preserves existing `Resources`) |
| `/api/v1/subject-categories` | `GET` | `StaffOnly` | List subject categories (optional `?activeOnly=true\|false`) |
| `/api/v1/subject-categories/{id}` | `GET` | `StaffOnly` | Get single subject category |
| `/api/v1/subject-categories` | `POST` | `ManagerOnly` | Create active subject category |
| `/api/v1/subject-categories/{id}` | `PUT` | `ManagerOnly` | Rename subject category |
| `/api/v1/subject-categories/{id}/activate` | `PUT` | `ManagerOnly` | Idempotent activate |
| `/api/v1/subject-categories/{id}/deactivate` | `PUT` | `ManagerOnly` | Idempotent deactivate (preserves existing `Resources`) |
| `/api/v1/member-categories` | `GET` | `StaffOnly` | List member categories |
| `/api/v1/member-categories/{id}` | `GET` | `StaffOnly` | Get single member category |
| `/api/v1/member-categories` | `POST` | `ManagerOnly` | Create member category policy |
| `/api/v1/member-categories/{id}` | `PUT` | `ManagerOnly` | Update member category policy (applies to subsequent transactions only per `BR-04`) |

> **Authorization note**: Authenticated staff (`Manager` and `Assistant`) may **read** configuration/lookup values needed for daily workflows; all **write** operations require the `ManagerOnly` policy (`HTTP 403` for Assistants, `HTTP 401` for anonymous callers).

## Key Validation & Data Integrity Rules

1. **Case-insensitive uniqueness**: Application services check `ToLower()` before insert/update (excluding self on update) and also translate PostgreSQL `23505` unique violations to `409 Conflict`.
2. **Member category renewal fields (`BR-04`, `BR-14`, `BR-36`)**: The approved Mini-SRS and Revised Logical Schema (§3.9) validate `MaxLoans >= 1`, `LoanDurationDays >= 1`, `MaxRenewals >= 0`, and `CollectionPeriodHours >= 1` only. `RenewalAllowed` and `MaxRenewals` are intentionally validated independently—neither `RenewalAllowed = false` with `MaxRenewals > 0` nor `RenewalAllowed = true` with `MaxRenewals = 0` is rejected, since the renewal service checks both flags on renewal requests (`BR-14`).
3. **Member category `IdType` protection**: Changing `MemberCategories.IdType` is rejected with `409 Conflict` if any `Members` record already references that category, preventing silent mismatch with immutable `Members.IdType`.
4. **Non-destructive lookup management**: No `DELETE` endpoints exist for lookup tables. `ResourceTypes` and `SubjectCategories` support deactivation; `MemberCategories` omits activate/deactivate because no `IsActive` column exists in the approved schema.
5. **Idempotent seeding preserved**: `DatabaseSeeder.SeedAsync` skips existing records and never overwrites administrator-updated `LibrarySettings` or `MemberCategories` values.

## Verification

- **Build**: `dotnet build UniversityLibrary.sln --no-restore` (`0` warnings, `0` errors)
- **Migrations**: `has-pending-model-changes` reports no drift
- **Tests**: `82 / 82` passed (`24` new validator unit tests + `6` new PostgreSQL 16 integration tests alongside all `52` baseline tests)
