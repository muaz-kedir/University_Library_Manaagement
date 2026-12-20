# Project Structure

```text
UniversityLibrary.sln

Library.Domain/                     # Core Model (zero project dependencies)
  Constants/
    DomainConstants.cs              # Check-constraint-aligned string constants
  Entities/                         # 18 domain entity classes
  Enums/                            # Reserved for future domain enums
  Exceptions/
    DomainException.cs              # Base domain invariant exception
  Library.Domain.csproj

Library.Application/                # Business workflows & contracts
  DTOs/                             # Request / Response / Public DTOs (future modules)
  Exceptions/
    AppException.cs                 # Base application workflow exception
  Interfaces/
    IClock.cs                       # UTC + Africa/Addis_Ababa time abstraction
  Services/                         # Application services (future modules)
  Validators/                       # FluentValidation validators (future modules)
  DependencyInjection.cs            # AddApplication()
  Library.Application.csproj

Library.Infrastructure/             # Persistence & external integrations
  Data/
    Configurations/                 # 18 IEntityTypeConfiguration<T> classes
    Migrations/                     # Preserved PostgreSQL InitialCreate migration
    Seed/
      DatabaseSeeder.cs             # Idempotent seed + BCrypt bootstrap Manager
    DesignTimeDbContextFactory.cs   # Npgsql design-time factory
    LibraryDbContext.cs             # 18 DbSets, schema public
  Repositories/                     # Reserved if repository abstractions are added
  Services/
    SystemClock.cs                  # Africa/Addis_Ababa IClock implementation
  DependencyInjection.cs            # AddInfrastructure(configuration)
  Library.Infrastructure.csproj

Library.Api/                        # HTTP host & Controller layer
  Controllers/
    HealthController.cs             # GET /health (no DbContext dependency)
  Extensions/                       # Reserved for host/auth/swagger extensions
  Middleware/                       # Reserved for exception/logging middleware
  Program.cs                        # Composition root (AddApplication + AddInfrastructure)
  appsettings.json
  appsettings.Development.json
  Library.Api.csproj

Library.Tests/
  Unit/
    ArchitectureDependencyTests.cs  # Automated layer & MVC boundary checks
  Integration/
    PostgreSqlTestFixture.cs        # Isolated per-run PostgreSQL DB via MigrateAsync()
    DatabaseSchemaIntegrationTests.cs # 16 live PostgreSQL integration tests
  Library.Tests.csproj

frontend/                           # React View layer placeholder
  src/
    components/
    pages/
    services/
    hooks/
    contexts/
  README.md

docs/
  architecture/                     # MVC & layered architecture docs
  database/                         # PostgreSQL schema, constraints, ER diagram, guides
```

## Planned Controllers (Subsequent Phases)
`AuthController`, `StaffController`, `PublicCatalogController`, `MembersController`, `ResourcesController`, `CopiesController`, `LoansController`, `RenewalsController`, `ReturnsController`, `ReservationsController`, `ResolutionsController`, `OverdueController`, `ReportsController`, `SettingsController`.
