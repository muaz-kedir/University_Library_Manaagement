# Public Catalog, Resources, and Authors Management

Implements Prompt 5 (`US-05`, `US-06`, `US-08`, `BR-28`, `BR-29`, `BR-30`, `BR-34`, Logical Schema §3.5–§3.7, and Technical Corrections Addendum 2.2) on the existing 18-table PostgreSQL 16 schema—**with zero schema changes and zero new migrations**.

## Layer Responsibilities

- **Domain** (`Library.Domain`): Reuses existing `Resource`, `Author`, `ResourceAuthor`, `Copy`, `ResourceType`, `SubjectCategory`, `LoanItem`, and `Reservation` entities unchanged.
- **Application** (`Library.Application`):
  - Separate public DTOs: `DTOs/Public/PublicCatalogDtos.cs` (`PublicCatalogQueryDto`, `PublicCatalogItemDto`, `PublicCatalogDetailDto`)
  - Staff DTOs: `DTOs/Authors/AuthorDtos.cs`, `DTOs/Resources/ResourceDtos.cs`
  - Service interfaces: `IPublicCatalogService`, `IAuthorService`, `IResourceService`
  - Validators: `Validators/CatalogValidators.cs`
- **Infrastructure** (`Library.Infrastructure`):
  - `PublicCatalogService`, `AuthorService`, `ResourceService` (all registered `Scoped` in `DependencyInjection.cs`)
  - Transactional author assignment, replacement/reordering, removal+compaction, and archive verification via EF Core + PostgreSQL
- **API** (`Library.Api`):
  - `CatalogController` (`/api/v1/catalog`, `[AllowAnonymous]`)
  - `AuthorsController` (`/api/v1/authors`, `[Authorize(Policy = StaffOnly)]`)
  - `ResourcesController` (`/api/v1/resources`, `[Authorize(Policy = StaffOnly)]`)

## API Endpoints

| Route | Method | Policy | Description |
|---|---|---|---|
| `/api/v1/catalog` | `GET` | Anonymous | Search/filter non-archived resources (`?search=&resourceTypeId=&subjectCategoryId=&page=1&pageSize=10`) |
| `/api/v1/catalog/{id}` | `GET` | Anonymous | Public detail + derived `AvailabilityStatus` (`404 "Resource not found."` if archived or missing) |
| `/api/v1/authors` | `GET` | `StaffOnly` | Paginated author list (`?search=&page=1&pageSize=10`) |
| `/api/v1/authors/{id}` | `GET` | `StaffOnly` | Author details with associated resources |
| `/api/v1/authors` | `POST` | `StaffOnly` | Create author (`FullName` is intentionally non-unique per Schema §3.5) |
| `/api/v1/authors/{id}` | `PUT` | `StaffOnly` | Update author name |
| `/api/v1/resources` | `GET` | `StaffOnly` | Staff list with `ShelfLocation`, `Status`, and derived `TotalCopies`/`AvailableCopies` |
| `/api/v1/resources/{id}` | `GET` | `StaffOnly` | Staff detail (Active or Archived) with ordered authors and derived copy counts |
| `/api/v1/resources` | `POST` | `StaffOnly` | Create Active resource with 0 copies and optional ordered `AuthorIds` (atomic transaction) |
| `/api/v1/resources/{id}` | `PUT` | `StaffOnly` | Update bibliographic metadata (newly assigned lookups must be active) |
| `/api/v1/resources/{id}/archive` | `PUT` | `StaffOnly` | Archive if 0 open `LoanItems` and 0 `Waiting`/`Allocated` `Reservations` (`BR-28`) |
| `/api/v1/resources/{id}/authors` | `GET` | `StaffOnly` | Ordered authors (`AuthorOrder ASC`) |
| `/api/v1/resources/{id}/authors` | `POST` | `StaffOnly` | Add author link (auto-assigns contiguous order when omitted; `409` on duplicate/order collision) |
| `/api/v1/resources/{id}/authors` | `PUT` | `StaffOnly` | Atomically replace/reorder full author list (`1..N` contiguous order; full rollback on error) |
| `/api/v1/resources/{id}/authors/{authorId}` | `DELETE` | `StaffOnly` | Remove author link and compact remaining `AuthorOrder` contiguously (`1..N`) |

## Authoritative RBAC Alignment Note

Prompt 5's draft table suggested Manager-only writes for resources/authors/resource-authors, but directed verifying permissions against the authoritative SRS. The **Mini-SRS (`US-06`, `US-08`, User Classes p. 2)** and **Architecture PDF** explicitly grant **both `Library Assistant` and `Library Manager` (`StaffOnly`)** resource registration/editing and archiving—reserving **permanent `DELETE` (`BR-27`, `BR-33`)** as **Manager-only**. Accordingly, `AuthorsController` and `ResourcesController` enforce `StaffOnly`.

## Validation & Database Relationships

- **`Resources`**: `Title` (`<= 250`), `PublicationYear` (`1000..9999`), optional `Publisher` (`<= 150`), optional `IsbnIssn` (`<= 20`, ISBN-10/ISBN-13/ISSN format), optional `ShelfLocation` (`<= 50`), optional `CoverImagePath` (`<= 260`, `.jpg`/`.jpeg`/`.png`).
- **Inactive lookup protection (Schema §3.3–§3.4)**: Assigning a nonexistent or deactivated `ResourceTypeId`/`SubjectCategoryId` on create—or *changing* to a deactivated one on update—returns `400 ValidationProblemDetails`. Keeping an already-assigned deactivated lookup while editing other metadata succeeds.
- **`Authors`**: `FullName` (`<= 150`, required). No unique constraint exists in Schema §3.5 or PostgreSQL, so distinct authors sharing a name are permitted.
- **`ResourceAuthors` (Addendum 2.2)**: `UQ (ResourceId, AuthorId)`, `UX (ResourceId, AuthorOrder)`, `CHECK (AuthorOrder BETWEEN 0 AND 255)`, max 255 authors per resource. Updates and removals run inside a single PostgreSQL transaction and flush removals before inserting contiguous `1..N` orders to eliminate swap collisions and preserve rollback atomicity.

## Public Information Disclosure Protection (`BR-29`, `BR-30`, `BR-34`)

- `PublicCatalogService` uses EF Core projections directly to `PublicCatalogItemDto` and `PublicCatalogDetailDto` filtered by `Resources.Status == 'Active'`.
- **Never queried or serialized**: `ShelfLocation`, `CopyId`, `Barcode`, `TotalCopies`, `AvailableCopies`, `Notes`, `ArchivedAt`, `CreatedAt`, `UpdatedAt`, `Member` data, or `Staff` data.
- Derived `AvailabilityStatus`: `"Available"` if at least one copy has `Status = 'Available'`, else `"Not available"`.

## Deferred Functionality (Out of Scope for Prompt 5)

- Physical copy registration/editing/listing (`US-07`, `BR-09`, `BR-10`).
- Manager-only permanent resource `DELETE` (`BR-27`, `BR-33` — deferred until copy/circulation modules are completed).
- Multipart cover image file upload (< 2 MB server-side binary storage); schema stores `CoverImagePath` only.
- Member management, circulation, reservations, copy resolutions, email notifications, background jobs, reports, and React frontend.

## Verification

- **Build**: `dotnet build UniversityLibrary.sln --no-restore` (`0 Warning(s), 0 Error(s)`)
- **Migrations**: `No changes have been made to the model since the last migration.` (18 tables unchanged)
- **Tests**: **`112 / 112` passed** (`26` new unit tests + `4` new PostgreSQL 16 integration tests alongside all `82` Prompt 1–4 tests)
