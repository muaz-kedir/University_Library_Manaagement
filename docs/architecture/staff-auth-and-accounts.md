# Staff Authentication and Account Management

Implements `US-01`, `US-02`, `BR-26`, and `BR-31` across the existing 4-project layered MVC architecture using **ASP.NET Core .NET 8**, **EF Core 8 (`Npgsql`)**, **PostgreSQL 16** (`public."Roles"` and `public."StaffUsers"`), **BCrypt**, **JWT Bearer**, and **FluentValidation**. **Zero database schema changes or migrations were required.**

## 1. Architecture & Components

| Layer | Files | Responsibility |
|---|---|---|
| `Library.Application` | `DTOs/Auth/AuthDtos.cs`, `DTOs/Staff/StaffDtos.cs`, `Interfaces/{IAuthenticationService,IStaffManagementService,IJwtTokenService}.cs`, `Validators/{LoginRequestValidator,StaffValidators}.cs` | Request/response DTOs (no `PasswordHash`), service contracts, validation rules |
| `Library.Infrastructure` | `Services/{JwtTokenService,AuthenticationService,StaffManagementService}.cs`, `Services/BCryptPasswordHasher.cs` (reused), `DependencyInjection.cs` | HS256 JWT generation, login & token validation, staff CRUD, PostgreSQL row-locked last-Manager guard |
| `Library.Api` | `Controllers/{AuthController,StaffController}.cs`, `Extensions/{PresentationServiceCollectionExtensions,AuthorizeOperationFilter}.cs` | Thin HTTP controllers, `OnTokenValidated` DB active/role check, Swagger per-operation Bearer annotations |

## 2. JWT Generation & Active-Account Validation

- **Token signing**: HS256 using `Jwt:SecretKey` (≥ 32 chars from env / `user-secrets`; never hardcoded).
- **Minimal claims**: `sub` / `ClaimTypes.NameIdentifier` (`StaffId`), `ClaimTypes.Name` (`Username`), `ClaimTypes.Role` (`Manager` or `Assistant`), and `jti`.
- **Expiration**: UTC `now + Jwt:ExpirationMinutes` (default `60`, valid range `1..1440`).
- **Deactivation & role-change enforcement**: `JwtBearerEvents.OnTokenValidated` performs an indexed primary-key lookup via `IAuthenticationService.ValidateActiveTokenAsync`. If the account is missing, `Inactive`, or its DB role no longer matches the token's role claim, authentication fails immediately with **`HTTP 401 Unauthorized`**.

## 3. Password Security

- Reuses the existing `IPasswordHasher` / `BCryptPasswordHasher` (`BCrypt.Net-Next`).
- Plaintext passwords and hashes are never stored, returned in DTOs, or written to Serilog logs.
- Unknown usernames run a dummy BCrypt check to reduce timing-based username enumeration.
- Unknown username, wrong password, and inactive account all return the identical generic `401` message: `"Invalid username or password."`.
- Creation password rules: `8..128` characters, at least one letter and one digit.

## 4. Roles & Permissions

- Exactly two approved roles exist in `public."Roles"`: **`Manager`** and **`Assistant`**. Role creation is not exposed.
- Registered library members (`public."Members"`) **never** authenticate.
- Policy **`StaffOnly`**: `Manager` or `Assistant`.
- Policy **`ManagerOnly`**: `Manager` only (`Assistant` receives **`HTTP 403 Forbidden`**).

## 5. REST API Endpoints

| Method | Route | Policy | Description | Status Codes |
|---|---|---|---|---|
| `POST` | `/api/v1/auth/login` | Anonymous | Authenticate active staff & issue JWT | `200`, `400`, `401` |
| `GET` | `/api/v1/auth/me` | `StaffOnly` | Return authenticated staff profile | `200`, `401` |
| `POST` | `/api/v1/staff` | `ManagerOnly` | Create active staff account (BCrypt hash) | `201`, `400`, `401`, `403`, `409` |
| `GET` | `/api/v1/staff?page=1&pageSize=10` | `ManagerOnly` | Paginated staff list (`PagedResult<StaffResponseDto>`) | `200`, `400`, `401`, `403` |
| `GET` | `/api/v1/staff/{id}` | `ManagerOnly` | Get safe staff details by ID | `200`, `401`, `403`, `404` |
| `PUT` | `/api/v1/staff/{id}` | `ManagerOnly` | Update `FullName` and `Email` only | `200`, `400`, `401`, `403`, `404` |
| `PUT` | `/api/v1/staff/{id}/role` | `ManagerOnly` | Change role (`Manager` ↔ `Assistant`) | `200`, `400`, `401`, `403`, `404`, `409` |
| `PUT` | `/api/v1/staff/{id}/activate` | `ManagerOnly` | Activate account (idempotent) | `200`, `401`, `403`, `404` |
| `PUT` | `/api/v1/staff/{id}/deactivate` | `ManagerOnly` | Deactivate account (idempotent, last-Manager guarded) | `200`, `401`, `403`, `404`, `409` |

## 6. Concurrency-Safe Last Active Manager Protection

Both `DeactivateAsync` and `ChangeRoleAsync` execute inside a PostgreSQL transaction that acquires an exclusive row lock on the single `Manager` role row:

```sql
SELECT "RoleId" FROM public."Roles" WHERE "RoleName" = 'Manager' FOR UPDATE
```

Because both operations serialize on the same row lock before counting remaining active Managers, two concurrent requests attempting to deactivate or demote the last two active Managers **cannot both succeed**: one commits leaving 1 active Manager, and the other throws `ConflictException` (`HTTP 409 Conflict`).

## 7. Testing Coverage

- **Unit** (`AuthAndStaffUnitTests.cs`): JWT generation/claims/expiry, invalid JWT config, BCrypt hash/verify, FluentValidation rules.
- **Integration / Authorization / PostgreSQL** (`AuthAndStaffIntegrationTests.cs`): anonymous `401`, generic invalid login `401`, Assistant `403` on all `/api/v1/staff` routes, Manager CRUD + `409` duplicate + `400` invalid role + `404` missing, BCrypt persistence, immediate `401` on deactivated/demoted issued JWT, single-Manager `409`, **concurrent deactivation race test**, **concurrent demotion race test**, and Swagger security annotations.
