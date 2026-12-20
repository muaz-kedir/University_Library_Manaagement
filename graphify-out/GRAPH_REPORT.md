# Graph Report - .  (2026-12-21)

## Corpus Check
- 103 files · ~4,490 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 677 nodes · 1154 edges · 56 communities (50 shown, 6 thin omitted)
- Extraction: 98% EXTRACTED · 2% INFERRED · 0% AMBIGUOUS · INFERRED: 20 edges (avg confidence: 0.5)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `3bac88c`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)
- DatabaseSchemaIntegrationTests
- Library.Infrastructure
- .TryHandleAsync()
- Library.Application.Interfaces
- Project: Library.Api
- Group 2: Resource Catalog (6 Tables)
- Library.Infrastructure.Data
- Library.Application.Exceptions
- ArchitectureDependencyTests.cs
- DomainConstants
- IEntityTypeConfiguration
- Library.Domain.Entities
- .SeedAsync()
- Library.Domain.Constants
- Database Migration Guide (PostgreSQL)
- http
- PresentationServiceCollectionExtensions.cs
- ApiFoundationFactory
- Library.Infrastructure.Data.Configurations
- .AddPresentation()
- LoanItem
- ApiFoundationIntegrationTests
- Program.cs
- LibraryDbContext
- Database Seed Data Specification
- Copy
- EmailNotification
- Loan
- RenewalRequest
- Reservation
- Resource
- StaffUser
- Library.Api.Extensions
- Security Foundation
- Database Implementation Overview (PostgreSQL)
- CorrelationIdMiddleware
- CopyResolution
- LibrarySettings
- MemberStatusHistory
- ResourceType
- API Conventions
- Architecture Overview — University Library Management System
- Dependency Rules
- PagedResult.cs
- Backend Foundation Overview
- Dependency Injection Strategy
- Centralized Error Handling
- Database Constraints and Indexes
- Database Relationships & ER Diagram
- Configuration Management
- MVC Responsibilities in ULMS
- Project Structure
- Request Flow
- ULMS Frontend (`View` Layer — Placeholder)
- README.md

## God Nodes (most connected - your core abstractions)
1. `Library.Domain.Constants` - 40 edges
2. `Library.Domain.Entities` - 40 edges
3. `LibraryDbContext` - 27 edges
4. `DatabaseSchemaIntegrationTests` - 26 edges
5. `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)` - 23 edges
6. `Library.Infrastructure.Data.Configurations` - 18 edges
7. `DomainConstants` - 16 edges
8. `Library.Infrastructure` - 15 edges
9. `Layer: ASP.NET Core Web API (.NET 8, Kestrel)` - 15 edges
10. `StaffUser` - 14 edges
11. `LoanItem` - 13 edges
12. `Member` - 12 edges

## Surprising Connections (you probably didn't know these)
- `Foundation: Health Checks (/health, /health/live, /health/ready)` --checks_readiness_of--> `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)`  [EXTRACTED]
  Library.Api/Controllers/HealthController.cs → Architecture-University-Library-Management-System.pdf
- `Tests: 37/37 Passing xUnit Suite` --verifies--> `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)`  [EXTRACTED]
  Library.Tests/Library.Tests.csproj → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: System Architecture PDF`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Logical Schema & Corrections Addendum`  [EXTRACTED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Mini-SRS PDF (v2.0)`  [EXTRACTED]
  GEMINI.md → Mini-SRS-University-Library-Management-System-with-Cover.pdf
- `University Library Management System (ULMS)` --implemented_with--> `Layer: ASP.NET Core Web API (.NET 8, Kestrel)`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `Project: Library.Infrastructure` --persists_to--> `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)`  [EXTRACTED]
  Library.Infrastructure/Library.Infrastructure.csproj → Architecture-University-Library-Management-System.pdf
- `Cross-Doc Alignment Notes (7 Resolved)` --resolves_email_phone_required--> `Table: Members`  [INFERRED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf

## Import Cycles
- None detected.

## Communities (56 total, 6 thin omitted)

### Community 0 - "DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)"
Cohesion: 0.06
Nodes (82): Cross-Doc Alignment Notes (7 Resolved), Correction 2.2: UX_ResourceAuthors_Resource_AuthorOrder, Correction 2.5: CK_EmailNotifications_Target + ReminderDate, Correction 2.1: UX_Members_IdType_IdNumber, Correction 2.4: UX_CopyResolutions_ReplacementCopyId, Correction 2.3: Reservations Filtered Unique Indexes, Correction 2.6: CollectionPeriodHours Exact Name, Doc: Logical Schema & Corrections Addendum (+74 more)

### Community 1 - "DatabaseSchemaIntegrationTests"
Cohesion: 0.16
Nodes (16): Copy1, Copy2, IAsyncLifetime, Fact, string, Task, DatabaseSchemaIntegrationTests, SeedGraph (+8 more)

### Community 2 - "Library.Infrastructure"
Cohesion: 0.07
Nodes (35): Library.Api, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.11), Library.Application, net8.0, Microsoft.NET.Sdk, Library.Domain, net8.0 (+27 more)

### Community 3 - ".TryHandleAsync()"
Cohesion: 0.08
Nodes (24): DbUpdateException, IExceptionHandler, IFileProvider, IHostEnvironment, InlineData, int, IReadOnlyList, string (+16 more)

### Community 4 - "Library.Application.Interfaces"
Cohesion: 0.07
Nodes (19): Library.Application.Interfaces, Library.Infrastructure.Services, DateOnly, DateTime, TimeZoneInfo, IClock, CancellationToken, Task (+11 more)

### Community 5 - "Project: Library.Api"
Cohesion: 0.09
Nodes (24): Doc: System Architecture PDF, Doc: Figma UI/UX Prototype, Doc: Mini-SRS PDF (v2.0), Token: Gold #A67828 / Cream #F7EEDD / Bg #F4F6F4, Component: 5 Semantic Status Pill Palettes, Token: Brand Green #174A38 / Sage #E4EFE9, Shell: Staff Workspace + Stepper Wizards, Design System: Haramaya ULMS (Figma) (+16 more)

### Community 6 - "Group 2: Resource Catalog (6 Tables)"
Cohesion: 0.08
Nodes (23): 10. `public.MemberCategories`, 11. `public.Members`, 12. `public.MemberStatusHistory`, 13. `public.Loans`, 14. `public.LoanItems`, 15. `public.RenewalRequests`, 16. `public.Reservations`, 17. `public.CopyResolutions` (+15 more)

### Community 7 - "Library.Infrastructure.Data"
Cohesion: 0.09
Nodes (13): Library.Infrastructure.Data.Migrations, Library.Tests.Integration, Library.Infrastructure.Data, ICollectionFixture, ModelBuilder, InitialCreate, InitialCreate, ModelBuilder (+5 more)

### Community 8 - "Library.Application.Exceptions"
Cohesion: 0.13
Nodes (12): Library.Application.Exceptions, Library.Domain.Exceptions, Library.Api.Middleware, Exception, AppException, ConflictException, ForbiddenException, NotFoundException (+4 more)

### Community 9 - "ArchitectureDependencyTests.cs"
Cohesion: 0.14
Nodes (10): ControllerBase, Library.Tests.Unit, Library.Api.Controllers, HttpGet, IActionResult, ApiControllerBase, HealthController, Fact (+2 more)

### Community 10 - "DomainConstants"
Cohesion: 0.21
Nodes (17): int, string, AccountStatuses, CopyStatuses, DomainConstants, EmailStatuses, EmailTypes, IdTypes (+9 more)

### Community 11 - "IEntityTypeConfiguration"
Cohesion: 0.16
Nodes (10): IEntityTypeConfiguration, DateTime, ICollection, Member, ICollection, MemberCategory, EntityTypeBuilder, MemberCategoryConfiguration (+2 more)

### Community 12 - "Library.Domain.Entities"
Cohesion: 0.20
Nodes (8): Library.Domain.Entities, ICollection, Author, ResourceAuthor, EntityTypeBuilder, AuthorConfiguration, EntityTypeBuilder, ResourceAuthorConfiguration

### Community 13 - ".SeedAsync()"
Cohesion: 0.43
Nodes (7): CancellationToken, IConfiguration, ILogger, LibraryDbContext, string, Task, DatabaseSeeder

### Community 14 - "Library.Domain.Constants"
Cohesion: 0.21
Nodes (6): Library.Domain.Constants, Library.Infrastructure.Data.Seed, ICollection, Role, EntityTypeBuilder, RoleConfiguration

### Community 15 - "Database Migration Guide (PostgreSQL)"
Cohesion: 0.17
Nodes (11): 1. Prerequisites, 2. Start Local PostgreSQL (Docker Compose), 3. Configure Connection String (Never Commit Secrets), 4. Apply Migrations, 5. Run Idempotent Seed Data, 6. Generate Idempotent SQL Script (Production Review), 7. Reset Development Database Safely, 8. Run PostgreSQL Integration Tests (+3 more)

### Community 16 - "http"
Cohesion: 0.27
Nodes (10): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+2 more)

### Community 17 - "PresentationServiceCollectionExtensions.cs"
Cohesion: 0.22
Nodes (6): ActionExecutingContext, ActionExecutionDelegate, Library.Api.Filters, IAsyncActionFilter, Task, FluentValidationFilter

### Community 18 - "ApiFoundationFactory"
Cohesion: 0.22
Nodes (6): Library.Tests.Fixtures, IWebHostBuilder, IDictionary, string, ApiFoundationFactory, WebApplicationFactory

### Community 19 - "Library.Infrastructure.Data.Configurations"
Cohesion: 0.25
Nodes (5): Library.Infrastructure.Data.Configurations, ICollection, SubjectCategory, EntityTypeBuilder, SubjectCategoryConfiguration

### Community 20 - ".AddPresentation()"
Cohesion: 0.53
Nodes (4): IConfiguration, IHostEnvironment, IServiceCollection, PresentationServiceCollectionExtensions

### Community 21 - "LoanItem"
Cohesion: 0.25
Nodes (6): DateOnly, DateTime, ICollection, LoanItem, EntityTypeBuilder, LoanItemConfiguration

### Community 22 - "ApiFoundationIntegrationTests"
Cohesion: 0.50
Nodes (3): Fact, Task, ApiFoundationIntegrationTests

### Community 23 - "Program.cs"
Cohesion: 0.25
Nodes (5): Library.Infrastructure, Library.Application, Program, IServiceCollection, DependencyInjection

### Community 24 - "LibraryDbContext"
Cohesion: 0.29
Nodes (6): DbContext, DbSet, IDesignTimeDbContextFactory, DesignTimeDbContextFactory, ModelBuilder, LibraryDbContext

### Community 25 - "Database Seed Data Specification"
Cohesion: 0.25
Nodes (7): 1. Roles (`public.Roles`), 2. Resource Types (`public.ResourceTypes`), 3. Subject Categories (`public.SubjectCategories`), 4. Member Categories (`public.MemberCategories`), 5. Library Settings (`public.LibrarySettings`), 6. Initial Manager Account (Controlled Bootstrap — No Hardcoded Password), Database Seed Data Specification

### Community 26 - "Copy"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Copy, EntityTypeBuilder, CopyConfiguration

### Community 27 - "EmailNotification"
Cohesion: 0.29
Nodes (5): DateOnly, DateTime, EmailNotification, EntityTypeBuilder, EmailNotificationConfiguration

### Community 28 - "Loan"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Loan, EntityTypeBuilder, LoanConfiguration

### Community 29 - "RenewalRequest"
Cohesion: 0.29
Nodes (5): DateOnly, DateTime, RenewalRequest, EntityTypeBuilder, RenewalRequestConfiguration

### Community 30 - "Reservation"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Reservation, EntityTypeBuilder, ReservationConfiguration

### Community 31 - "Resource"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Resource, EntityTypeBuilder, ResourceConfiguration

### Community 32 - "StaffUser"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, StaffUser, EntityTypeBuilder, StaffUserConfiguration

### Community 33 - "Library.Api.Extensions"
Cohesion: 0.29
Nodes (5): Library.Api.Extensions, string, AuthorizationPolicies, string, CorsOptions

### Community 34 - "Security Foundation"
Cohesion: 0.29
Nodes (6): Authorization Policies, CORS Protection, JWT Bearer Authentication (Preparation Only), Logging Hygiene, Password Hashing, Security Foundation

### Community 35 - "Database Implementation Overview (PostgreSQL)"
Cohesion: 0.29
Nodes (6): 1. Technology Stack, 2. SQL Server → PostgreSQL Type & Syntax Mapping, 3. Project Layout, 4. Technical Corrections Addendum Preserved, 5. Concurrency & Integrity Patterns, Database Implementation Overview (PostgreSQL)

### Community 36 - "CorrelationIdMiddleware"
Cohesion: 0.29
Nodes (5): HttpContext, string, Task, CorrelationIdMiddleware, RequestDelegate

### Community 37 - "CopyResolution"
Cohesion: 0.33
Nodes (4): DateTime, CopyResolution, EntityTypeBuilder, CopyResolutionConfiguration

### Community 38 - "LibrarySettings"
Cohesion: 0.33
Nodes (4): DateTime, LibrarySettings, EntityTypeBuilder, LibrarySettingsConfiguration

### Community 39 - "MemberStatusHistory"
Cohesion: 0.33
Nodes (4): DateTime, MemberStatusHistory, EntityTypeBuilder, MemberStatusHistoryConfiguration

### Community 40 - "ResourceType"
Cohesion: 0.33
Nodes (4): ICollection, ResourceType, EntityTypeBuilder, ResourceTypeConfiguration

### Community 41 - "API Conventions"
Cohesion: 0.40
Nodes (4): API Conventions, Response & Privacy Conventions, Routing, Swagger / OpenAPI

### Community 42 - "Architecture Overview — University Library Management System"
Cohesion: 0.40
Nodes (4): Architecture Overview — University Library Management System, Four Backend Projects, System Architecture Diagram, Technology Stack (Locked)

### Community 43 - "Dependency Rules"
Cohesion: 0.40
Nodes (4): Allowed Project References, Automated Enforcement, Dependency Rules, Forbidden Dependencies

### Community 44 - "PagedResult.cs"
Cohesion: 0.50
Nodes (3): Library.Application.Common, IReadOnlyList, PagedResult

### Community 45 - "Backend Foundation Overview"
Cohesion: 0.50
Nodes (3): Backend Foundation Overview, Deliberately Deferred to Business-Module Phases, Foundation Capabilities Delivered

### Community 46 - "Dependency Injection Strategy"
Cohesion: 0.50
Nodes (3): Dependency Injection Strategy, Health Checks Registration, Service Lifetimes

### Community 47 - "Centralized Error Handling"
Cohesion: 0.50
Nodes (3): Centralized Error Handling, Exception → HTTP Status Mapping, Safety Rules

### Community 48 - "Database Constraints and Indexes"
Cohesion: 0.50
Nodes (3): 1. Unique Constraints & Unique Indexes, 2. CHECK Constraints, Database Constraints and Indexes

### Community 49 - "Database Relationships & ER Diagram"
Cohesion: 0.50
Nodes (3): Database Relationships & ER Diagram, Entity-Relationship Diagram (All 18 Tables), Foreign Key Catalog (28 Total)

## Knowledge Gaps
- **118 isolated node(s):** `net8.0`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Microsoft.EntityFrameworkCore.Design (8.0.11)`, `Serilog.AspNetCore (8.0.3)`, `Swashbuckle.AspNetCore (6.9.0)` (+113 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **6 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.