# Database Migration Guide (PostgreSQL)

## 1. Prerequisites

- PostgreSQL 16 (via Docker Compose or local installation)
- .NET SDK (projects target `net8.0`; on hosts with only `.NET 10` runtime installed, prefix `dotnet ef` / `dotnet test` with `DOTNET_ROLL_FORWARD=Major`)
- Local EF Core tool manifest restored:

```bash
dotnet tool restore
```

## 2. Start Local PostgreSQL (Docker Compose)

> [!NOTE]
> Default host port is **`5434`** (`${POSTGRES_PORT:-5434}:5432`) so it does not collide with existing local PostgreSQL services on ports `5432`/`5433`. Override `POSTGRES_PORT=5432` if port `5432` is free.

```bash
export POSTGRES_PASSWORD="<STRONG_LOCAL_PASSWORD>"
export POSTGRES_PORT=5434
docker compose up -d
```

## 3. Configure Connection String (Never Commit Secrets)

### Development (`dotnet user-secrets`)
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5434;Database=UniversityLibraryDB;Username=postgres;Password=<STRONG_LOCAL_PASSWORD>;" \
  --project Library.Api
```

### Production Environment Variable
```bash
export ConnectionStrings__DefaultConnection="Host=<HOST>;Port=5432;Database=UniversityLibraryDB;Username=ulms_app;Password=<STRONG_PROD_PASSWORD>;SSL Mode=Require;"
```
Use a dedicated least-privilege PostgreSQL role (`ulms_app`) in production — never a superuser account.

## 4. Apply Migrations

```bash
dotnet ef database update --project Library.Api
```

## 5. Run Idempotent Seed Data

```bash
dotnet run --project Library.Api -- --seed-only
```

To bootstrap the initial `Manager` account safely (no hardcoded password):
```bash
dotnet user-secrets set "BootstrapManager:FullName" "Library Manager" --project Library.Api
dotnet user-secrets set "BootstrapManager:Username" "manager" --project Library.Api
dotnet user-secrets set "BootstrapManager:Email" "manager@haramaya.edu.et" --project Library.Api
dotnet user-secrets set "BootstrapManager:Password" "<STRONG_UNIQUE_PASSWORD>" --project Library.Api
dotnet run --project Library.Api -- --seed-only
```
Remove `BootstrapManager:Password` from user-secrets after initial provisioning.

## 6. Generate Idempotent SQL Script (Production Review)

```bash
dotnet ef migrations script --idempotent --project Library.Api --output docs/database/migrations-idempotent.sql
```

## 7. Reset Development Database Safely

> [!WARNING]
> Only run against a local development database — never production.

```bash
dotnet ef database drop --force --project Library.Api
dotnet ef database update --project Library.Api
dotnet run --project Library.Api -- --seed-only
```

## 8. Run PostgreSQL Integration Tests

```bash
export ULMS_TEST_CONNECTION_STRING="Host=localhost;Port=5434;Database=postgres;Username=postgres;Password=<STRONG_LOCAL_PASSWORD>;"
dotnet test
```

Each test run provisions an isolated `ulms_test_<guid>` database via `MigrateAsync()`, executes all **16 integration tests** (including transaction rollback, concurrent borrowing, concurrent reservation allocation with `SELECT ... FOR UPDATE`, and isolated seeding), and drops the temporary database on cleanup.
