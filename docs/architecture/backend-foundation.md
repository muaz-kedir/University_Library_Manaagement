# Backend Foundation Overview

The ULMS backend foundation builds on the 4-project layered MVC architecture (`Library.Domain`, `Library.Application`, `Library.Infrastructure`, `Library.Api`) and PostgreSQL 16 (`EF Core 8.0.11` + `Npgsql 8.0.11`).

## Foundation Capabilities Delivered

| Capability | Location | Notes |
|---|---|---|
| Global Exception Handling | `Library.Api/Middleware/GlobalExceptionHandler.cs` | RFC 7807 `ProblemDetails` / `ValidationProblemDetails`, maps app + Postgres errors |
| Correlation ID Tracking | `Library.Api/Middleware/CorrelationIdMiddleware.cs` | Reads/sets `X-Correlation-Id`, enriches Serilog `LogContext` |
| Request Validation | `Library.Api/Filters/FluentValidationFilter.cs` | Automatic DI-driven `FluentValidation` execution |
| Structured Logging | `Library.Api/Program.cs` + `appsettings*.json` | `Serilog.AspNetCore` console + request logging |
| OpenAPI / Swagger v1 | `PresentationServiceCollectionExtensions.cs` | XML comments, JWT Bearer security scheme, Dev-only by default |
| JWT & RBAC Foundation | `JwtOptions.cs`, `AuthorizationPolicies.cs` | Issuer, Audience, SigningKey, Lifetime checks; `StaffOnly` & `ManagerOnly` policies |
| CORS Policy | `CorsOptions.cs` | Named policy `UlmsFrontend`, config-driven origins (never `AllowAnyOrigin` + credentials) |
| Health Checks | `HealthController.cs`, `/health/live`, `/health/ready` | Liveness vs PostgreSQL readiness |
| Core Interfaces | `IClock`, `IEmailSender`, `IPasswordHasher` | Application-layer abstractions implemented in Infrastructure |
| Pagination Envelope | `Library.Application/Common/PagedResult.cs` | Shared typed pagination model |
| Base Controller | `Library.Api/Controllers/ApiControllerBase.cs` | Route prefix `/api/v1/[controller]`, JSON responses |

## Deliberately Deferred to Business-Module Phases
Auth login/staff CRUD, members, resources, copies, borrowing, renewals, returns, resolutions, reservations, overdue jobs, SMTP MailKit delivery, and the 6 oversight reports are intentionally **not** implemented yet.
