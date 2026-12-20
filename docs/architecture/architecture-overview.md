# Architecture Overview — University Library Management System

The **University Library Management System (ULMS)** uses an **MVC-style separation of responsibilities** organized inside a **four-project layered backend architecture** with **ASP.NET Core .NET 8**, **Entity Framework Core 8 (Npgsql)**, **PostgreSQL 16**, and a **React SPA** frontend (`View` layer).

## System Architecture Diagram

```mermaid
flowchart LR
    subgraph View["View Layer (React SPA - frontend/)"]
        PublicUI["Public Catalog UI"]
        StaffUI["Staff Workspace UI"]
    end

    subgraph Api["Library.Api (Controller / HTTP Host)"]
        Controllers["REST Controllers\n(No DbContext access)"]
        Middleware["Auth (JWT), Role Policies,\nException Handler, Logging"]
    end

    subgraph App["Library.Application (Workflows & Models)"]
        Interfaces["Service & Infra Interfaces\n(e.g. IClock, I*Service)"]
        Services["Application Services\n(BR-01 to BR-37)"]
        DTOs["Request / Response DTOs\n& FluentValidation"]
    end

    subgraph Domain["Library.Domain (Core Model)"]
        Entities["18 Domain Entities"]
        Constants["DomainConstants &\nDomainException"]
    end

    subgraph Infra["Library.Infrastructure (Persistence & External)"]
        DbContext["LibraryDbContext\n(EF Core 8 + Npgsql)"]
        Configs["18 Entity Configurations\n& Migrations"]
        External["SystemClock, MailKit SMTP,\nBackground Jobs, Seeder"]
    end

    DB[("PostgreSQL 16\nUniversityLibraryDB\n(18 tables, public schema)")]

    PublicUI -->|HTTPS / JSON| Controllers
    StaffUI -->|HTTPS / JSON + JWT| Middleware
    Middleware --> Controllers
    Controllers --> DTOs
    Controllers --> Services
    Services --> Interfaces
    Services --> Entities
    Infra -.->|implements| Interfaces
    Infra --> Entities
    DbContext --> Configs
    DbContext --> DB
    External --> DB
```

## Four Backend Projects

| Project | Responsibility | Depends On |
|---|---|---|
| **`Library.Domain`** | Pure core domain: 18 entities, domain constants, enums, domain exceptions | *(None)* |
| **`Library.Application`** | Use-case workflows: service interfaces, services, DTOs, validators, app exceptions | `Library.Domain` |
| **`Library.Infrastructure`** | Technical implementations: EF Core 8 `LibraryDbContext`, 18 Fluent configs, Npgsql migrations, seeder, `SystemClock`, future email/jobs/repos | `Library.Application`, `Library.Domain` |
| **`Library.Api`** | HTTP host & composition root: controllers, middleware, JWT/RBAC, Swagger, DI wiring (`AddApplication` + `AddInfrastructure`) | `Library.Application`, `Library.Infrastructure` |

## Technology Stack (Locked)

- **Backend**: ASP.NET Core Web API (`net8.0`, C#)
- **Database**: PostgreSQL 16 (`UniversityLibraryDB`, 18 tables, schema `public`)
- **ORM**: Entity Framework Core `8.0.11` with `Npgsql.EntityFrameworkCore.PostgreSQL 8.0.11` *(no SQL Server, no Prisma)*
- **Frontend**: React SPA (Vite, React Router, Axios) — *to be implemented in `frontend/`*
- **Auth**: Stateless JWT for staff accounts (members never log in)
- **Email / Validation / Logging / Testing**: MailKit SMTP, FluentValidation, Serilog, xUnit
