# Graph Report - .  (2026-12-21)

## Corpus Check
- 115 files · ~4,651 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 841 nodes · 1569 edges · 73 communities (64 shown, 9 thin omitted)
- Extraction: 98% EXTRACTED · 2% INFERRED · 0% AMBIGUOUS · INFERRED: 36 edges (avg confidence: 0.5)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `e2cc5e9`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- StaffResponseDto
- AuthenticationService
- DatabaseSchemaIntegrationTests
- Library.Infrastructure
- .TryHandleAsync()
- IClock
- Group 2: Resource Catalog (6 Tables)
- Library.Application.Interfaces
- DomainConstants
- Module: Resources & Copies
- Library.Application.Exceptions
- InitialCreate
- Library.Infrastructure.Data.Configurations
- AuthAndStaffIntegrationTests
- IEntityTypeConfiguration
- DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)
- Library.Domain.Constants
- .SeedAsync()
- FoundationUnitTests.cs
- Layer: ASP.NET Core Web API (.NET 8, Kestrel)
- Project: Library.Api
- Module: Circulation
- Database Migration Guide (PostgreSQL)
- Module: Reservations
- .AddPresentation()
- http
- Library.Infrastructure.Data
- LibraryDbContext
- Staff Authentication and Account Management
- LoanItem
- ApiFoundationIntegrationTests
- Doc: Logical Schema & Corrections Addendum
- Library.Domain.Entities
- Database Seed Data Specification
- Job: ReservationExpiryJob (Hourly)
- EmailNotification
- Loan
- RenewalRequest
- Reservation
- Resource
- StaffUser
- Security Foundation
- Database Implementation Overview (PostgreSQL)
- ApiFoundationFactory
- CorrelationIdMiddleware
- MemberStatusHistory
- ResourceType
- Role
- SubjectCategory
- .OnActionExecutionAsync()
- Library.Infrastructure/DependencyInjection.cs
- AuthorizeOperationFilter
- .SendAsync()
- ArchitectureDependencyTests
- Module: Members
- API Conventions
- Architecture Overview — University Library Management System
- Dependency Rules
- JwtTokenService.cs
- Backend Foundation Overview
- Dependency Injection Strategy
- Centralized Error Handling
- Database Constraints and Indexes
- Database Relationships & ER Diagram
- Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31)
- Configuration Management
- MVC Responsibilities in ULMS
- Project Structure
- Request Flow
- ULMS Frontend (`View` Layer — Placeholder)
- AuthorizationPolicies.cs
- CorsOptions.cs
- README.md

## God Nodes (most connected - your core abstractions)
1. `Library.Domain.Constants` - 44 edges
2. `Library.Domain.Entities` - 42 edges
3. `LibraryDbContext` - 29 edges
4. `StaffResponseDto` - 27 edges
5. `DatabaseSchemaIntegrationTests` - 26 edges
6. `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)` - 22 edges
7. `Library.Application.Interfaces` - 18 edges
8. `Library.Infrastructure.Data.Configurations` - 18 edges
9. `Library.Infrastructure` - 17 edges
10. `StaffManagementService` - 17 edges
11. `DomainConstants` - 16 edges
12. `StaffUser` - 15 edges

## Surprising Connections (you probably didn't know these)
- `Foundation: Health Checks (/health, /health/live, /health/ready)` --checks_readiness_of--> `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)`  [EXTRACTED]
  Library.Api/Controllers/HealthController.cs → Architecture-University-Library-Management-System.pdf
- `Guard: OnTokenValidated Active Account & Role Check` --validates_against--> `Table: StaffUsers`  [EXTRACTED]
  Library.Api/Extensions/PresentationServiceCollectionExtensions.cs → University_Library_Logical_Schema_Revised_Final (1).pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: System Architecture PDF`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Logical Schema & Corrections Addendum`  [EXTRACTED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Mini-SRS PDF (v2.0)`  [EXTRACTED]
  GEMINI.md → Mini-SRS-University-Library-Management-System-with-Cover.pdf
- `University Library Management System (ULMS)` --implemented_by--> `Project: Library.Api`  [EXTRACTED]
  GEMINI.md → Library.Api/Library.Api.csproj
- `Project: Library.Infrastructure` --persists_to--> `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)`  [EXTRACTED]
  Library.Infrastructure/Library.Infrastructure.csproj → Architecture-University-Library-Management-System.pdf
- `Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31)` --implements--> `Module: Auth & Staff`  [EXTRACTED]
  Library.Api/Controllers/AuthController.cs → Architecture-University-Library-Management-System.pdf

## Import Cycles
- None detected.

## Communities (73 total, 9 thin omitted)

### Community 0 - "StaffResponseDto"
Cohesion: 0.10
Nodes (30): AbstractValidator, HttpPut, ActionResult, CancellationToken, HttpGet, HttpPost, ProducesResponseType, Task (+22 more)

### Community 1 - "AuthenticationService"
Cohesion: 0.06
Nodes (34): AllowAnonymous, Authorize, ControllerBase, HttpGet, IActionResult, ApiControllerBase, ActionResult, CancellationToken (+26 more)

### Community 2 - "DatabaseSchemaIntegrationTests"
Cohesion: 0.15
Nodes (18): Copy1, Copy2, IAsyncLifetime, ICollectionFixture, Fact, string, Task, DatabaseSchemaIntegrationTests (+10 more)

### Community 3 - "Library.Infrastructure"
Cohesion: 0.07
Nodes (37): Library.Api, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.11), Library.Application, net8.0, Microsoft.NET.Sdk, Library.Domain, net8.0 (+29 more)

### Community 4 - ".TryHandleAsync()"
Cohesion: 0.08
Nodes (26): DbUpdateException, IExceptionHandler, IFileProvider, IHostEnvironment, InlineData, int, IReadOnlyList, string (+18 more)

### Community 5 - "IClock"
Cohesion: 0.09
Nodes (17): DateOnly, DateTime, TimeZoneInfo, IClock, BCryptPasswordHasher, DateOnly, DateTime, TimeZoneInfo (+9 more)

### Community 6 - "Group 2: Resource Catalog (6 Tables)"
Cohesion: 0.08
Nodes (23): 10. `public.MemberCategories`, 11. `public.Members`, 12. `public.MemberStatusHistory`, 13. `public.Loans`, 14. `public.LoanItems`, 15. `public.RenewalRequests`, 16. `public.Reservations`, 17. `public.CopyResolutions` (+15 more)

### Community 7 - "Library.Application.Interfaces"
Cohesion: 0.20
Nodes (8): Library.Application.Interfaces, Library.Api.Extensions, Library.Application.DTOs.Auth, Library.Application.Common, Library.Infrastructure.Services, Library.Application.Validators, Library.Api.Controllers, Library.Application.DTOs.Staff

### Community 8 - "DomainConstants"
Cohesion: 0.20
Nodes (17): int, string, AccountStatuses, CopyStatuses, DomainConstants, EmailStatuses, EmailTypes, IdTypes (+9 more)

### Community 9 - "Module: Resources & Copies"
Cohesion: 0.17
Nodes (17): Module: Configuration, Module: Public Catalog, Module: Resources & Copies, Role: Public User (Unauthenticated), BR-28/33: Archive w/ Zero Active; Delete Only No-History (Mgr), BR-04/36: Member Category & Config Validation (snapshot at txn), BR-29/30/34: Active Only, Hide Shelf/CopyId/Barcode, Derived Avail, Table: Authors (+9 more)

### Community 10 - "Library.Application.Exceptions"
Cohesion: 0.17
Nodes (9): Library.Application.Exceptions, Library.Api.Filters, AppException, ConflictException, ForbiddenException, NotFoundException, IDictionary, RequestValidationException (+1 more)

### Community 11 - "InitialCreate"
Cohesion: 0.13
Nodes (9): Library.Infrastructure.Data.Migrations, ModelBuilder, InitialCreate, InitialCreate, ModelBuilder, LibraryDbContextModelSnapshot, Migration, MigrationBuilder (+1 more)

### Community 12 - "Library.Infrastructure.Data.Configurations"
Cohesion: 0.15
Nodes (10): Library.Infrastructure.Data.Configurations, DateTime, ICollection, Member, ICollection, MemberCategory, EntityTypeBuilder, MemberCategoryConfiguration (+2 more)

### Community 13 - "AuthAndStaffIntegrationTests"
Cohesion: 0.33
Nodes (5): HttpClient, Fact, string, Task, AuthAndStaffIntegrationTests

### Community 14 - "IEntityTypeConfiguration"
Cohesion: 0.15
Nodes (10): IEntityTypeConfiguration, DateTime, ICollection, Copy, DateTime, CopyResolution, EntityTypeBuilder, CopyConfiguration (+2 more)

### Community 15 - "DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)"
Cohesion: 0.32
Nodes (15): Cross-Doc Alignment Notes (7 Resolved), DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF), Module: Overdue & Notifications, BR-12/13/32: Loan Limit, DueDate Calc & Overdue Block (1 Txn), BR-24/25: Daily Overdue (No Fines), Day 1 & q3d Email, Max 3 Retries, Table: EmailNotifications, Table: LoanItems, Table: Loans (+7 more)

### Community 16 - "Library.Domain.Constants"
Cohesion: 0.18
Nodes (8): Library.Domain.Constants, ICollection, Author, ResourceAuthor, EntityTypeBuilder, AuthorConfiguration, EntityTypeBuilder, ResourceAuthorConfiguration

### Community 17 - ".SeedAsync()"
Cohesion: 0.43
Nodes (7): CancellationToken, IConfiguration, ILogger, LibraryDbContext, string, Task, DatabaseSeeder

### Community 18 - "FoundationUnitTests.cs"
Cohesion: 0.17
Nodes (8): Library.Domain.Exceptions, Library.Tests.Unit, Library.Api.Middleware, Library.Application, Exception, IServiceCollection, DependencyInjection, DomainException

### Community 19 - "Layer: ASP.NET Core Web API (.NET 8, Kestrel)"
Cohesion: 0.18
Nodes (13): Doc: System Architecture PDF, Doc: Figma UI/UX Prototype, Doc: Mini-SRS PDF (v2.0), Token: Gold #A67828 / Cream #F7EEDD / Bg #F4F6F4, Component: 5 Semantic Status Pill Palettes, Token: Brand Green #174A38 / Sage #E4EFE9, Shell: Staff Workspace + Stepper Wizards, Design System: Haramaya ULMS (Figma) (+5 more)

### Community 20 - "Project: Library.Api"
Cohesion: 0.18
Nodes (13): Foundation: CorrelationIdMiddleware (X-Correlation-Id), Foundation: CORS Policy (UlmsFrontend), Foundation: GlobalExceptionHandler (IExceptionHandler), Foundation: Health Checks (/health, /health/live, /health/ready), Foundation: JWT Options + StaffOnly/ManagerOnly Policies, Foundation: Serilog Structured Logging, Foundation: Swagger / OpenAPI v1 (Dev Only), Foundation: FluentValidationFilter (Auto 400) (+5 more)

### Community 21 - "Module: Circulation"
Cohesion: 0.21
Nodes (13): Module: Circulation, Module: Resolutions, BR-09/10/11: Unique CopyId, Optional Unique Barcode, Available Only, BR-14/15: Renewal Eligibility & Pending Reservation Block, BR-23: Manager Resolution (Repair, Replace+Archive, Write-off), BR-20/21/22: Good->Avail/Reserved; Damaged/Lost->Manager Queue, Table: Copies, Table: CopyResolutions (+5 more)

### Community 22 - "Database Migration Guide (PostgreSQL)"
Cohesion: 0.17
Nodes (11): 1. Prerequisites, 2. Start Local PostgreSQL (Docker Compose), 3. Configure Connection String (Never Commit Secrets), 4. Apply Migrations, 5. Run Idempotent Seed Data, 6. Generate Idempotent SQL Script (Production Review), 7. Reset Development Database Safely, 8. Run PostgreSQL Integration Tests (+3 more)

### Community 23 - "Module: Reservations"
Cohesion: 0.23
Nodes (12): Module: Auth & Staff, Module: Reports, Module: Reservations, Role: Library Assistant (DB: 'Assistant'), Role: Library Manager (DB: 'Manager'), Stakeholder: Registered Library Member, BR-16/17: No-Avail Check, 1 Active/Res, FIFO Skip Inactive, BR-26/27/31/37: BCrypt/JWT, Last Manager Guard, HTTP 403 (+4 more)

### Community 24 - ".AddPresentation()"
Cohesion: 0.40
Nodes (5): JwtBearerEvents, IConfiguration, IHostEnvironment, IServiceCollection, PresentationServiceCollectionExtensions

### Community 25 - "http"
Cohesion: 0.27
Nodes (10): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+2 more)

### Community 26 - "Library.Infrastructure.Data"
Cohesion: 0.33
Nodes (4): Library.Infrastructure.Data.Seed, Library.Tests.Fixtures, Library.Tests.Integration, Library.Infrastructure.Data

### Community 27 - "LibraryDbContext"
Cohesion: 0.22
Nodes (6): DbContext, DbSet, IDesignTimeDbContextFactory, DesignTimeDbContextFactory, ModelBuilder, LibraryDbContext

### Community 28 - "Staff Authentication and Account Management"
Cohesion: 0.22
Nodes (8): 1. Architecture & Components, 2. JWT Generation & Active-Account Validation, 3. Password Security, 4. Roles & Permissions, 5. REST API Endpoints, 6. Concurrency-Safe Last Active Manager Protection, 7. Testing Coverage, Staff Authentication and Account Management

### Community 29 - "LoanItem"
Cohesion: 0.25
Nodes (6): DateOnly, DateTime, ICollection, LoanItem, EntityTypeBuilder, LoanItemConfiguration

### Community 30 - "ApiFoundationIntegrationTests"
Cohesion: 0.50
Nodes (3): Fact, Task, ApiFoundationIntegrationTests

### Community 31 - "Doc: Logical Schema & Corrections Addendum"
Cohesion: 0.25
Nodes (8): Correction 2.2: UX_ResourceAuthors_Resource_AuthorOrder, Correction 2.5: CK_EmailNotifications_Target + ReminderDate, Correction 2.1: UX_Members_IdType_IdNumber, Correction 2.4: UX_CopyResolutions_ReplacementCopyId, Correction 2.3: Reservations Filtered Unique Indexes, Correction 2.6: CollectionPeriodHours Exact Name, Doc: Logical Schema & Corrections Addendum, Table: LibrarySettings

### Community 32 - "Library.Domain.Entities"
Cohesion: 0.32
Nodes (5): Library.Domain.Entities, DateTime, LibrarySettings, EntityTypeBuilder, LibrarySettingsConfiguration

### Community 33 - "Database Seed Data Specification"
Cohesion: 0.25
Nodes (7): 1. Roles (`public.Roles`), 2. Resource Types (`public.ResourceTypes`), 3. Subject Categories (`public.SubjectCategories`), 4. Member Categories (`public.MemberCategories`), 5. Library Settings (`public.LibrarySettings`), 6. Initial Manager Account (Controlled Bootstrap — No Hardcoded Password), Database Seed Data Specification

### Community 34 - "Job: ReservationExpiryJob (Hourly)"
Cohesion: 0.32
Nodes (8): Infra: IClock (Africa/Addis_Ababa, EAT), Job: ReservationExpiryJob (Hourly), Job: OverdueJob (Daily), Layer: Data Access (EF Core 8 + Npgsql + LibraryDbContext), Layer: Application Services (C# + FluentValidation), BR-18/19/35: Collection Window (24h) & Hourly Expiry Job, Integration: MailKit SMTP (Port 587 TLS), US-16: Hold Allocation, Expiry & Collection

### Community 35 - "EmailNotification"
Cohesion: 0.29
Nodes (5): DateOnly, DateTime, EmailNotification, EntityTypeBuilder, EmailNotificationConfiguration

### Community 36 - "Loan"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Loan, EntityTypeBuilder, LoanConfiguration

### Community 37 - "RenewalRequest"
Cohesion: 0.29
Nodes (5): DateOnly, DateTime, RenewalRequest, EntityTypeBuilder, RenewalRequestConfiguration

### Community 38 - "Reservation"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Reservation, EntityTypeBuilder, ReservationConfiguration

### Community 39 - "Resource"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Resource, EntityTypeBuilder, ResourceConfiguration

### Community 40 - "StaffUser"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, StaffUser, EntityTypeBuilder, StaffUserConfiguration

### Community 41 - "Security Foundation"
Cohesion: 0.29
Nodes (6): Authorization Policies, CORS Protection, JWT Bearer Authentication (Preparation Only), Logging Hygiene, Password Hashing, Security Foundation

### Community 42 - "Database Implementation Overview (PostgreSQL)"
Cohesion: 0.29
Nodes (6): 1. Technology Stack, 2. SQL Server → PostgreSQL Type & Syntax Mapping, 3. Project Layout, 4. Technical Corrections Addendum Preserved, 5. Concurrency & Integrity Patterns, Database Implementation Overview (PostgreSQL)

### Community 43 - "ApiFoundationFactory"
Cohesion: 0.29
Nodes (6): IWebHostBuilder, Program, IDictionary, string, ApiFoundationFactory, WebApplicationFactory

### Community 44 - "CorrelationIdMiddleware"
Cohesion: 0.29
Nodes (5): HttpContext, string, Task, CorrelationIdMiddleware, RequestDelegate

### Community 45 - "MemberStatusHistory"
Cohesion: 0.33
Nodes (4): DateTime, MemberStatusHistory, EntityTypeBuilder, MemberStatusHistoryConfiguration

### Community 46 - "ResourceType"
Cohesion: 0.33
Nodes (4): ICollection, ResourceType, EntityTypeBuilder, ResourceTypeConfiguration

### Community 47 - "Role"
Cohesion: 0.33
Nodes (4): ICollection, Role, EntityTypeBuilder, RoleConfiguration

### Community 48 - "SubjectCategory"
Cohesion: 0.33
Nodes (4): ICollection, SubjectCategory, EntityTypeBuilder, SubjectCategoryConfiguration

### Community 49 - ".OnActionExecutionAsync()"
Cohesion: 0.33
Nodes (5): ActionExecutingContext, ActionExecutionDelegate, IAsyncActionFilter, Task, FluentValidationFilter

### Community 50 - "Library.Infrastructure/DependencyInjection.cs"
Cohesion: 0.33
Nodes (4): Library.Infrastructure, IConfiguration, IServiceCollection, DependencyInjection

### Community 51 - "AuthorizeOperationFilter"
Cohesion: 0.33
Nodes (4): IOperationFilter, AuthorizeOperationFilter, OpenApiOperation, OperationFilterContext

### Community 52 - ".SendAsync()"
Cohesion: 0.40
Nodes (4): CancellationToken, Task, EmailMessage, IEmailSender

### Community 54 - "Module: Members"
Cohesion: 0.40
Nodes (6): Module: Members, BR-01/02/03: Registered Member & Unique (IdType, IdNumber) + Email, BR-05/06/07/08: Member Status, Unreturned Block & Audit History, Table: MemberStatusHistory, US-09: Register & Update Members, US-10: Member Status & Audit History

### Community 55 - "API Conventions"
Cohesion: 0.40
Nodes (4): API Conventions, Response & Privacy Conventions, Routing, Swagger / OpenAPI

### Community 56 - "Architecture Overview — University Library Management System"
Cohesion: 0.40
Nodes (4): Architecture Overview — University Library Management System, Four Backend Projects, System Architecture Diagram, Technology Stack (Locked)

### Community 57 - "Dependency Rules"
Cohesion: 0.40
Nodes (4): Allowed Project References, Automated Enforcement, Dependency Rules, Forbidden Dependencies

### Community 58 - "JwtTokenService.cs"
Cohesion: 0.50
Nodes (4): int, string, JwtTokenService, JwtTokenSettings

### Community 59 - "Backend Foundation Overview"
Cohesion: 0.50
Nodes (3): Backend Foundation Overview, Deliberately Deferred to Business-Module Phases, Foundation Capabilities Delivered

### Community 60 - "Dependency Injection Strategy"
Cohesion: 0.50
Nodes (3): Dependency Injection Strategy, Health Checks Registration, Service Lifetimes

### Community 61 - "Centralized Error Handling"
Cohesion: 0.50
Nodes (3): Centralized Error Handling, Exception → HTTP Status Mapping, Safety Rules

### Community 62 - "Database Constraints and Indexes"
Cohesion: 0.50
Nodes (3): 1. Unique Constraints & Unique Indexes, 2. CHECK Constraints, Database Constraints and Indexes

### Community 63 - "Database Relationships & ER Diagram"
Cohesion: 0.50
Nodes (3): Database Relationships & ER Diagram, Entity-Relationship Diagram (All 18 Tables), Foreign Key Catalog (28 Total)

### Community 64 - "Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31)"
Cohesion: 0.50
Nodes (4): Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31), Guard: Last Active Manager Row Lock (FOR UPDATE), Tests: 52/52 Passing xUnit Suite, Guard: OnTokenValidated Active Account & Role Check

## Knowledge Gaps
- **127 isolated node(s):** `net8.0`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Microsoft.EntityFrameworkCore.Design (8.0.11)`, `Serilog.AspNetCore (8.0.3)`, `Swashbuckle.AspNetCore (6.9.0)` (+122 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **9 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.