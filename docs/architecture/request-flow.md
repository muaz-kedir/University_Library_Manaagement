# Request Flow

Every request follows one strict direction through the layers, and every response returns back through the same boundaries.

```mermaid
sequenceDiagram
    participant V as React View (frontend/)
    participant C as ASP.NET Core Controller (Library.Api)
    participant A as Application Service (Library.Application)
    participant D as Domain Model (Library.Domain)
    participant I as Infrastructure / EF Core (Library.Infrastructure)
    participant DB as PostgreSQL 16 (UniversityLibraryDB)

    V->>C: HTTPS Request + JSON DTO (+ JWT if staff endpoint)
    Note over C: Auth middleware verifies JWT & role policy (401/403)
    C->>A: Invoke service method with request DTO
    A->>A: Validate inputs & business rules (BR-01..BR-37)
    A->>I: Begin transaction / query or persist
    I->>D: Materialize / update domain entities
    I->>DB: SQL via EF Core 8 + Npgsql (constraints & partial unique indexes)
    DB-->>I: Rows / commit / constraint violation
    I-->>A: Result or persistence exception
    A-->>C: Response DTO (or AppException -> 400/404/409)
    C-->>V: HTTP status code + JSON response DTO
```

## Key Guarantees

1. **Controllers stay thin**: No `LibraryDbContext` injection, no SQL, no multi-table transaction logic.
2. **One transaction per multi-table workflow**: Handled in Application services via Infrastructure abstractions.
3. **Database as final referee**: PostgreSQL partial unique indexes and CHECK constraints backstop concurrency (SQLState `23505`).
4. **Public catalog privacy (`BR-30`)**: Separate public controller + dedicated public DTOs prevent leaking `ShelfLocation`, `CopyId`, `Barcode`, or member fields.
5. **Time zone consistency**: `IClock` resolves `Africa/Addis_Ababa` (`EAT`, UTC+3) for calendar due dates and background jobs while storing UTC `timestamptz`.
