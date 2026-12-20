# Centralized Error Handling

ULMS handles exceptions centrally via ASP.NET Core 8's `IExceptionHandler` ([GlobalExceptionHandler.cs](file:///home/muazkedir/Desktop/University_Library_Manaagement/Library.Api/Middleware/GlobalExceptionHandler.cs)) paired with [CorrelationIdMiddleware.cs](file:///home/muazkedir/Desktop/University_Library_Manaagement/Library.Api/Middleware/CorrelationIdMiddleware.cs).

## Exception → HTTP Status Mapping

| Exception | HTTP Status | Title | Body |
|---|---:|---|---|
| `RequestValidationException`, `FluentValidation.ValidationException` | `400` | `Validation Failed` | `ValidationProblemDetails` with `errors` dictionary |
| Model binding failure (`ApiBehaviorOptions`) | `400` | `Validation Failed` | `ValidationProblemDetails` with `errors` dictionary |
| PostgreSQL `23514` (`CheckViolation`) / `23502` (`NotNullViolation`) | `400` | `Constraint Violation` / `Required Field Missing` | Safe `ProblemDetails` |
| `UnauthorizedAppException`, `UnauthorizedAccessException` | `401` | `Unauthorized` | `ProblemDetails` |
| `ForbiddenException` | `403` | `Forbidden` | `ProblemDetails` |
| `NotFoundException` | `404` | `Not Found` | `ProblemDetails` |
| `ConflictException`, `DomainException` | `409` | `Conflict` / `Domain Rule Violation` | `ProblemDetails` |
| PostgreSQL `23505` (`UniqueViolation`) / `23503` (`ForeignKeyViolation`) | `409` | `Conflict` | Safe `ProblemDetails` (no SQL/constraint leak) |
| Any unhandled exception | `500` | `Internal Server Error` | Generic `ProblemDetails` |

## Safety Rules
- Never expose stack traces, SQL text, connection strings, secrets, or sensitive record values in responses.
- Every error includes `traceId` and `correlationId` for log lookup.
- Server errors (`5xx`) are logged at `Error` level with full exception details internally via Serilog; client errors (`4xx`) at `Warning` level.
