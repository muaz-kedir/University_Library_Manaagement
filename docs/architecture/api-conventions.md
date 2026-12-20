# API Conventions

## Routing
- **Business controllers** inherit `ApiControllerBase`: `/api/v1/[controller]` (e.g., `/api/v1/resources`, `/api/v1/members`, `/api/v1/loans`).
- **Operational probes**:
  - `GET /health` — backward-compatible root liveness check (`200 OK`)
  - `GET /health/live` — process liveness (`200 OK`)
  - `GET /health/ready` — dependency readiness including PostgreSQL (`200 OK` or `503 Service Unavailable`)

## Response & Privacy Conventions
- **Success**: return explicit DTOs with standard HTTP statuses (`200 OK`, `201 Created`, `204 No Content`).
- **Errors**: always return RFC 7807 `application/problem+json` (`ProblemDetails` / `ValidationProblemDetails`). Never return `HTTP 200` for failed operations.
- **Pagination**: use `PagedResult<T>` (`Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`, `HasPreviousPage`, `HasNextPage`).
- **Correlation**: every response echoes `X-Correlation-Id`.
- **Never expose**: EF Core entities directly, `PasswordHash`, staff tokens/secrets, or (on public endpoints per `BR-30`) member data, `ShelfLocation`, `CopyId`, or `Barcode`.

## Swagger / OpenAPI
- Title: `University Library Management System API` (`v1`).
- Enabled only in `Development` (or when `Swagger:Enabled=true`).
- Defines JWT Bearer security scheme for staff endpoints; public catalog endpoints must remain `[AllowAnonymous]` and unmarked as requiring auth.
