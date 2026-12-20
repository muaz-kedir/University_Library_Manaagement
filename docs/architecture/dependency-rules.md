# Dependency Rules

## Allowed Project References

```text
Library.Domain         -> (none)
Library.Application    -> Library.Domain
Library.Infrastructure -> Library.Application, Library.Domain
Library.Api            -> Library.Application, Library.Infrastructure
Library.Tests          -> Library.Domain, Library.Application, Library.Infrastructure, Library.Api
React (frontend/)      -> HTTP API endpoints on Library.Api only (never PostgreSQL)
```

## Forbidden Dependencies

| From | To | Why Forbidden |
|---|---|---|
| `Library.Domain` | `Application`, `Infrastructure`, `Api`, EF Core, Npgsql | Domain must remain pure and persistence-agnostic. |
| `Library.Application` | `Infrastructure`, `Api`, Npgsql | Application depends on abstractions/interfaces, not concrete DB drivers or HTTP hosts. |
| `Library.Infrastructure` | `Api` | Persistence must not depend on web controllers or host startup. |
| `Library.Api/Controllers/*` | `LibraryDbContext` (direct constructor injection) | Controllers must delegate to Application services, never query EF Core directly. |
| `frontend/` | PostgreSQL directly | Zero trust; all access goes through authenticated/authorized REST endpoints. |

## Automated Enforcement

[ArchitectureDependencyTests.cs](file:///home/muazkedir/Desktop/University_Library_Manaagement/Library.Tests/Unit/ArchitectureDependencyTests.cs) runs inside `dotnet test` and fails the build/test pipeline if any forbidden assembly reference or direct `LibraryDbContext` controller dependency is introduced.
