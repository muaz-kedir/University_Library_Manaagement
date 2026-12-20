# MVC Responsibilities in ULMS

ULMS applies **Model–View–Controller** conceptually across the full web stack—**without traditional Razor Views** and **without duplicating the React frontend**.

| MVC Role | Where It Lives | Responsibility | Must NOT Do |
|---|---|---|---|
| **Model** | `Library.Domain/Entities/`, `Library.Domain/Constants/`, `Library.Application/DTOs/` | Core business entities (`Member`, `Resource`, `Copy`, `Loan`, `LoanItem`, `Reservation`, `StaffUser`, `RenewalRequest`, etc.), domain constants/invariants, and API request/response DTOs. | Depend on HTTP, ASP.NET Core controllers, SQL details, or UI rendering. |
| **View** | `frontend/src/` (React SPA) | Public Catalog and Staff Workspace UI, client-side UX validation, role-aware navigation, Axios HTTP requests with JWT `Authorization` header. | Connect directly to PostgreSQL, enforce authoritative security/business rules, or duplicate backend logic in Razor Views. |
| **Controller** | `Library.Api/Controllers/` | Receive HTTP requests, enforce route/role policies (`401`/`403`), forward DTOs to Application services, return HTTP status codes (`200`/`201`/`400`/`404`) and response DTOs. | Access `LibraryDbContext` directly, run raw SQL, or embed multi-table business workflows. |

## Supporting Architectural Layers

- **`Library.Application`** coordinates use cases between **Controller** and **Model**/**Infrastructure**.
- **`Library.Infrastructure`** implements persistence (`LibraryDbContext` + Npgsql/PostgreSQL), clock (`SystemClock`), seeding (`DatabaseSeeder`), and future email/background-job integrations.
