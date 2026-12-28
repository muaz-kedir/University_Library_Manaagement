# Graph Report - /home/muazkedir/Desktop/University_Library_Manaagement  (2026-12-22)

## Corpus Check
- 158 files · ~0 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 1637 nodes · 3860 edges · 119 communities (79 shown, 40 thin omitted)
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 126 edges (avg confidence: 0.79)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `91ec085`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- .CreateDbContext
- StaffResponseDto
- BorrowingCheckoutIntegrationTests
- PagedResult
- ResourceService
- MemberDetailDto
- ResourceTypeResponseDto
- SubjectCategoryResponseDto
- CopyResponseDto
- Library.Domain.Constants
- MemberCategoryResponseDto
- .TryHandleAsync
- .ListOpen
- .List
- .List
- AbstractValidator
- DatabaseSchemaIntegrationTests
- Library.Application.Interfaces
- IClock
- Library.Infrastructure.Services
- .SeedAsync
- .Update
- Group 2: Resource Catalog (6 Tables)
- Table: Copies
- Library.Infrastructure.Data
- Layer: ASP.NET Core Web API (.NET 8, Kestrel)
- Module: Circulation
- DomainConstants
- InitialCreate
- AppException
- Library.Application.Common
- CopyManagementIntegrationTests
- Table: StaffUsers
- Table: Reservations
- Project: Library.Api
- Database Migration Guide (PostgreSQL)
- IEntityTypeConfiguration
- Reservation
- Member
- DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)
- Job: ReservationExpiryJob (Hourly)
- .AddPresentation
- Resource
- StaffUser
- CatalogValidatorsUnitTests
- ConfigurationValidatorsUnitTests
- MemberValidatorsUnitTests
- LibraryDbContext
- Design System: Haramaya ULMS (Figma)
- Staff Authentication and Account Management
- Author
- ApiFoundationIntegrationTests
- FoundationUnitTests.cs
- Database Seed Data Specification
- CopyValidatorsUnitTests
- ReturnValidatorsUnitTests
- Security Foundation
- Database Implementation Overview (PostgreSQL)
- CorrelationIdMiddleware
- LoanItem
- LoanValidatorsUnitTests
- RenewalValidatorsUnitTests
- .OnActionExecutionAsync
- AuthorizeOperationFilter
- .SendAsync
- RenewalRequest
- ArchitectureDependencyTests
- API Conventions
- Architecture Overview — University Library Management System
- Dependency Rules
- LibrarySettings
- MemberCategory
- MemberStatusHistory
- ResourceType
- Backend Foundation Overview
- Dependency Injection Strategy
- Centralized Error Handling
- Database Constraints and Indexes
- Database Relationships & ER Diagram
- Library.Application/DependencyInjection.cs
- .AddInfrastructure
- Configuration Management
- MVC Responsibilities in ULMS
- Project Structure
- Request Flow
- ULMS Frontend (`View` Layer — Placeholder)
- AuthorizationPolicies.cs
- CorsOptions.cs
- README.md
- Authorize
- HttpClient
- HttpGet
- HttpPut
- IActionResult
- InlineData
- List
- BCrypt.Net-Next (4.0.3)
- coverlet.collector (6.0.2)
- FluentValidation (11.11.0)
- FluentValidation.DependencyInjectionExtensions (11.11.0)
- Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)
- Microsoft.AspNetCore.Mvc.Testing (8.0.11)
- Microsoft.EntityFrameworkCore (8.0.11)
- Microsoft.Extensions.Configuration.Abstractions (8.0.0)
- Microsoft.Extensions.Configuration.Binder (8.0.2)
- Microsoft.Extensions.DependencyInjection.Abstractions (8.0.2)
- Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (8.0.11)
- Microsoft.Extensions.Logging.Abstractions (8.0.2)
- Microsoft.Extensions.Options.ConfigurationExtensions (8.0.0)
- Microsoft.NET.Test.Sdk (17.11.1)
- Npgsql.EntityFrameworkCore.PostgreSQL (8.0.11)
- Serilog.AspNetCore (8.0.3)
- Swashbuckle.AspNetCore (6.9.0)
- System.IdentityModel.Tokens.Jwt (7.1.2)
- xunit (2.9.2)
- xunit.runner.visualstudio (2.8.2)
- ProducesResponseType
- Microsoft.NET.Sdk.Web
- Theory

## God Nodes (most connected - your core abstractions)
1. `Library.Domain.Constants` - 65 edges
2. `Library.Domain.Entities` - 59 edges
3. `Library.Application.Interfaces` - 58 edges
4. `LibraryDbContext` - 39 edges
5. `ReturnProcessingIntegrationTests` - 38 edges
6. `Library.Application.Common` - 35 edges
7. `Library.Infrastructure.Data` - 32 edges
8. `PagedResult` - 29 edges
9. `Library.Application.Exceptions` - 29 edges
10. `StaffResponseDto` - 27 edges

## Surprising Connections (you probably didn't know these)
- `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)` --checks_readiness_of--> `Foundation: Health Checks (/health, /health/live, /health/ready)`  [EXTRACTED]
  Architecture-University-Library-Management-System.pdf → Library.Api/Controllers/HealthController.cs
- `Table: LoanItems` --maps_lost_missing_condition--> `Cross-Doc Alignment Notes (7 Resolved)`  [INFERRED]
  University_Library_Logical_Schema_Revised_Final (1).pdf → GEMINI.md
- `Module Implemented: Borrowing & Checkout (US-11, BR-01, BR-04, BR-06, BR-11..13, BR-28, BR-32)` --protects--> `Guard: Deadlock-Free Lock Order (Members FOR UPDATE -> Copies ASC FOR UPDATE)`  [EXTRACTED]
  docs/architecture/borrowing-and-checkout.md → Library.Infrastructure/Services/LoanService.cs
- `University Library Management System (ULMS)` --documented_by--> `Doc: System Architecture PDF`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Logical Schema & Corrections Addendum`  [EXTRACTED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf

## Import Cycles
- None detected.

## Communities (119 total, 40 thin omitted)

### Community 0 - ".CreateDbContext"
Cohesion: 0.07
Nodes (42): CommandEventData, DbCommand, DbCommandInterceptor, DbDataReader, HttpStatusCode, ICollectionFixture, InterceptionResult, DateOnly (+34 more)

### Community 1 - "StaffResponseDto"
Cohesion: 0.06
Nodes (46): AllowAnonymous, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, ProducesResponseType, Task (+38 more)

### Community 2 - "BorrowingCheckoutIntegrationTests"
Cohesion: 0.06
Nodes (36): CopyIds, IAsyncLifetime, IWebHostBuilder, Program, IDictionary, string, ApiFoundationFactory, Fact (+28 more)

### Community 3 - "PagedResult"
Cohesion: 0.05
Nodes (47): ControllerBase, ApiControllerBase, ActionResult, CancellationToken, HttpGet, ProducesResponseType, Task, CatalogController (+39 more)

### Community 4 - "ResourceService"
Cohesion: 0.11
Nodes (31): HttpDelete, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IActionResult (+23 more)

### Community 5 - "MemberDetailDto"
Cohesion: 0.12
Nodes (28): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+20 more)

### Community 6 - "ResourceTypeResponseDto"
Cohesion: 0.13
Nodes (24): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+16 more)

### Community 7 - "SubjectCategoryResponseDto"
Cohesion: 0.13
Nodes (24): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+16 more)

### Community 8 - "CopyResponseDto"
Cohesion: 0.13
Nodes (23): ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task, CopiesController (+15 more)

### Community 9 - "Library.Domain.Constants"
Cohesion: 0.11
Nodes (3): Library.Domain.Constants, Library.Domain.Entities, Library.Infrastructure.Data.Configurations

### Community 10 - "MemberCategoryResponseDto"
Cohesion: 0.12
Nodes (25): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+17 more)

### Community 11 - ".TryHandleAsync"
Cohesion: 0.08
Nodes (24): DbUpdateException, IExceptionHandler, IFileProvider, IHostEnvironment, int, IReadOnlyList, string, JwtOptions (+16 more)

### Community 12 - ".ListOpen"
Cohesion: 0.11
Nodes (25): IQueryable, ActionResult, CancellationToken, HttpGet, HttpPost, ProducesResponseType, Task, ReturnsController (+17 more)

### Community 13 - ".List"
Cohesion: 0.14
Nodes (22): ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task, AuthorsController (+14 more)

### Community 14 - ".List"
Cohesion: 0.12
Nodes (24): ActionResult, CancellationToken, HttpGet, HttpPost, ProducesResponseType, Task, LoansController, DateOnly (+16 more)

### Community 15 - "AbstractValidator"
Cohesion: 0.09
Nodes (28): AbstractValidator, GeneratedRegex, string, AddResourceAuthorRequestValidator, AuthorListQueryValidator, CreateAuthorRequestValidator, CreateResourceRequestValidator, PublicCatalogQueryValidator (+20 more)

### Community 16 - "DatabaseSchemaIntegrationTests"
Cohesion: 0.20
Nodes (12): Copy1, Copy2, Fact, List, string, Task, DatabaseSchemaIntegrationTests, SeedGraph (+4 more)

### Community 17 - "Library.Application.Interfaces"
Cohesion: 0.15
Nodes (7): Library.Application.Interfaces, Library.Application.Exceptions, Library.Api.Extensions, Library.Api.Filters, Library.Application.DTOs.Configuration, Library.Api.Controllers, Library.Application.DTOs.Staff

### Community 18 - "IClock"
Cohesion: 0.07
Nodes (23): GeneratedTokenResult, DateOnly, DateTime, TimeZoneInfo, IClock, IJwtTokenService, BCryptPasswordHasher, int (+15 more)

### Community 19 - "Library.Infrastructure.Services"
Cohesion: 0.09
Nodes (7): Library.Application.DTOs.Copies, Library.Tests.Unit, Library.Infrastructure.Services, Library.Application.DTOs.Renewals, Library.Application.Validators, Library.Application.DTOs.Loans, Library.Application.DTOs.Returns

### Community 20 - ".SeedAsync"
Cohesion: 0.17
Nodes (14): CancellationToken, IConfiguration, ILogger, LibraryDbContext, string, Task, DatabaseSeeder, Fact (+6 more)

### Community 21 - ".Update"
Cohesion: 0.12
Nodes (20): ActionResult, Authorize, CancellationToken, HttpGet, HttpPut, ProducesResponseType, Task, SettingsController (+12 more)

### Community 22 - "Group 2: Resource Catalog (6 Tables)"
Cohesion: 0.08
Nodes (23): 10. `public.MemberCategories`, 11. `public.Members`, 12. `public.MemberStatusHistory`, 13. `public.Loans`, 14. `public.LoanItems`, 15. `public.RenewalRequests`, 16. `public.Reservations`, 17. `public.CopyResolutions` (+15 more)

### Community 23 - "Table: Copies"
Cohesion: 0.17
Nodes (21): Correction 2.2: UX_ResourceAuthors_Resource_AuthorOrder, Guard: Exact SRS Duplicate Barcode Error + Concurrent 23505 Recovery (BR-10), Module Implemented: Public Catalog, Resources, Authors & Archive (US-05, US-06, US-08, BR-28..30, BR-34), Module Implemented: Physical Copy Management & Permanent Delete (US-07, US-08, BR-09..11, BR-21, BR-27, BR-33), Guard: Public Catalog DTO Projection Hides Private Copy/Shelf/Member/Staff Data (BR-30), Guard: Transactional ResourceAuthors Replace & Contiguous Compaction (Addendum 2.2), Guard: Manager-Only Row-Locked Permanent Delete Requiring Archived & Zero History (BR-27, BR-33), Module: Public Catalog (+13 more)

### Community 24 - "Library.Infrastructure.Data"
Cohesion: 0.33
Nodes (5): Library.Infrastructure.Data.Seed, Library.Application.DTOs.Auth, Library.Tests.Fixtures, Library.Tests.Integration, Library.Infrastructure.Data

### Community 25 - "Layer: ASP.NET Core Web API (.NET 8, Kestrel)"
Cohesion: 0.19
Nodes (18): Guard: Deadlock-Free Lock Order (Members FOR UPDATE -> Copies ASC FOR UPDATE), Guard: Composite (IdType, IdNumber) Uniqueness & Immutable Identity (Addendum 2.1), Module Implemented: Member Management & Status Administration (US-09, US-10, BR-01..03, BR-05, BR-07, BR-08), Guard: Members Row Lock (FOR UPDATE) + Open-Loan Check + Atomic MemberStatusHistory (BR-07, BR-08), External: USB Barcode Scanner, Infra: Web Server (IIS / Nginx, HTTPS 443), Layer: ASP.NET Core Web API (.NET 8, Kestrel), Layer: React SPA (Vite + Router + Axios) (+10 more)

### Community 26 - "Module: Circulation"
Cohesion: 0.20
Nodes (18): Module Implemented: Borrowing & Checkout (US-11, BR-01, BR-04, BR-06, BR-11..13, BR-28, BR-32), Guard: Copy Status Must Be Borrowed for Renewal Approval, Guard: Renewal Deadlock-Free Lock Order (Members -> Copies -> LoanItems -> Resources FOR UPDATE), Module Implemented: Loan Renewal & History (US-12, F-11, BR-04, BR-06, BR-14, BR-15, BR-32), Guard: Return-Triggered FIFO Allocation & HoldAvailable Dedup (CollectionPeriodHours), Guard: Return Deadlock-Free Lock Order (Members ASC -> Copies -> LoanItems -> Resources -> Reservations ASC) + 5x Queue Retry, Module Implemented: Return Processing & Copy Conditions (US-13, F-12, BR-17, BR-18, BR-20..25), Tests: 272/272 Passing xUnit Suite (+10 more)

### Community 27 - "DomainConstants"
Cohesion: 0.20
Nodes (17): int, string, AccountStatuses, CopyStatuses, DomainConstants, EmailStatuses, EmailTypes, IdTypes (+9 more)

### Community 28 - "InitialCreate"
Cohesion: 0.13
Nodes (9): Library.Infrastructure.Data.Migrations, ModelBuilder, InitialCreate, InitialCreate, ModelBuilder, LibraryDbContextModelSnapshot, Migration, MigrationBuilder (+1 more)

### Community 29 - "AppException"
Cohesion: 0.12
Nodes (9): Exception, AppException, ConflictException, ForbiddenException, NotFoundException, IDictionary, RequestValidationException, UnauthorizedAppException (+1 more)

### Community 30 - "Library.Application.Common"
Cohesion: 0.19
Nodes (5): Library.Application.DTOs.Public, Library.Application.DTOs.Authors, Library.Application.Common, Library.Application.DTOs.Members, Library.Application.DTOs.Resources

### Community 31 - "CopyManagementIntegrationTests"
Cohesion: 0.28
Nodes (7): Fact, HttpClient, int, JsonSerializerOptions, string, Task, CopyManagementIntegrationTests

### Community 32 - "Table: StaffUsers"
Cohesion: 0.19
Nodes (14): Correction 2.4: UX_CopyResolutions_ReplacementCopyId, Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31), Guard: Last Active Manager Row Lock (FOR UPDATE), Guard: OnTokenValidated Active Account & Role Check, Module: Auth & Staff, BR-23: Manager Resolution (Repair, Replace+Archive, Write-off), BR-26/27/31/37: BCrypt/JWT, Last Manager Guard, HTTP 403, Table: CopyResolutions (+6 more)

### Community 33 - "Table: Reservations"
Cohesion: 0.21
Nodes (13): Cross-Doc Alignment Notes (7 Resolved), Correction 2.5: CK_EmailNotifications_Target + ReminderDate, Correction 2.1: UX_Members_IdType_IdNumber, Correction 2.3: Reservations Filtered Unique Indexes, Correction 2.6: CollectionPeriodHours Exact Name, Doc: Logical Schema & Corrections Addendum, BR-01/02/03: Registered Member & Unique (IdType, IdNumber) + Email, BR-16/17: No-Avail Check, 1 Active/Res, FIFO Skip Inactive (+5 more)

### Community 34 - "Project: Library.Api"
Cohesion: 0.18
Nodes (13): Foundation: CorrelationIdMiddleware (X-Correlation-Id), Foundation: CORS Policy (UlmsFrontend), Foundation: GlobalExceptionHandler (IExceptionHandler), Foundation: Health Checks (/health, /health/live, /health/ready), Foundation: JWT Options + StaffOnly/ManagerOnly Policies, Foundation: Serilog Structured Logging, Foundation: Swagger / OpenAPI v1 (Dev Only), Foundation: FluentValidationFilter (Auto 400) (+5 more)

### Community 35 - "Database Migration Guide (PostgreSQL)"
Cohesion: 0.17
Nodes (11): 1. Prerequisites, 2. Start Local PostgreSQL (Docker Compose), 3. Configure Connection String (Never Commit Secrets), 4. Apply Migrations, 5. Run Idempotent Seed Data, 6. Generate Idempotent SQL Script (Production Review), 7. Reset Development Database Safely, 8. Run PostgreSQL Integration Tests (+3 more)

### Community 36 - "IEntityTypeConfiguration"
Cohesion: 0.21
Nodes (10): IEntityTypeConfiguration, DateTime, ICollection, Copy, DateTime, CopyResolution, EntityTypeBuilder, CopyConfiguration (+2 more)

### Community 37 - "Reservation"
Cohesion: 0.20
Nodes (10): DateOnly, DateTime, EmailNotification, DateTime, ICollection, Reservation, EntityTypeBuilder, EmailNotificationConfiguration (+2 more)

### Community 38 - "Member"
Cohesion: 0.20
Nodes (10): DateTime, ICollection, Loan, DateTime, ICollection, Member, EntityTypeBuilder, LoanConfiguration (+2 more)

### Community 39 - "DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)"
Cohesion: 0.33
Nodes (11): Module Implemented: Configuration & Lookup Data (US-03, US-04, BR-04, BR-18, BR-36), Guard: Block MemberCategory IdType Change With Existing Members, DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF), Module: Configuration, BR-04/36: Member Category & Config Validation (snapshot at txn), Table: MemberCategories, Table: ResourceTypes, Table: LibrarySettings (+3 more)

### Community 40 - "Job: ReservationExpiryJob (Hourly)"
Cohesion: 0.22
Nodes (11): Infra: IClock (Africa/Addis_Ababa, EAT), Job: ReservationExpiryJob (Hourly), Job: OverdueJob (Daily), Layer: Data Access (EF Core 8 + Npgsql + LibraryDbContext), Layer: Application Services (C# + FluentValidation), Stakeholder: Registered Library Member, BR-18/19/35: Collection Window (24h) & Hourly Expiry Job, BR-24/25: Daily Overdue (No Fines), Day 1 & q3d Email, Max 3 Retries (+3 more)

### Community 41 - ".AddPresentation"
Cohesion: 0.40
Nodes (5): JwtBearerEvents, IConfiguration, IHostEnvironment, IServiceCollection, PresentationServiceCollectionExtensions

### Community 42 - "Resource"
Cohesion: 0.22
Nodes (9): DateTime, ICollection, Resource, ICollection, SubjectCategory, EntityTypeBuilder, ResourceConfiguration, EntityTypeBuilder (+1 more)

### Community 43 - "StaffUser"
Cohesion: 0.22
Nodes (9): ICollection, Role, DateTime, ICollection, StaffUser, EntityTypeBuilder, RoleConfiguration, EntityTypeBuilder (+1 more)

### Community 44 - "CatalogValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, CatalogValidatorsUnitTests

### Community 45 - "ConfigurationValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, ConfigurationValidatorsUnitTests

### Community 46 - "MemberValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, MemberValidatorsUnitTests

### Community 47 - "LibraryDbContext"
Cohesion: 0.25
Nodes (6): DbContext, DbSet, IDesignTimeDbContextFactory, DesignTimeDbContextFactory, ModelBuilder, LibraryDbContext

### Community 48 - "Design System: Haramaya ULMS (Figma)"
Cohesion: 0.22
Nodes (9): Doc: System Architecture PDF, Doc: Figma UI/UX Prototype, Doc: Mini-SRS PDF (v2.0), Token: Gold #A67828 / Cream #F7EEDD / Bg #F4F6F4, Component: 5 Semantic Status Pill Palettes, Token: Brand Green #174A38 / Sage #E4EFE9, Shell: Staff Workspace + Stepper Wizards, Design System: Haramaya ULMS (Figma) (+1 more)

### Community 49 - "Staff Authentication and Account Management"
Cohesion: 0.22
Nodes (8): 1. Architecture & Components, 2. JWT Generation & Active-Account Validation, 3. Password Security, 4. Roles & Permissions, 5. REST API Endpoints, 6. Concurrency-Safe Last Active Manager Protection, 7. Testing Coverage, Staff Authentication and Account Management

### Community 50 - "Author"
Cohesion: 0.28
Nodes (7): ICollection, Author, ResourceAuthor, EntityTypeBuilder, AuthorConfiguration, EntityTypeBuilder, ResourceAuthorConfiguration

### Community 51 - "ApiFoundationIntegrationTests"
Cohesion: 0.50
Nodes (3): Fact, Task, ApiFoundationIntegrationTests

### Community 52 - "FoundationUnitTests.cs"
Cohesion: 0.36
Nodes (4): Library.Domain.Exceptions, Library.Infrastructure, Library.Api.Middleware, Library.Application

### Community 53 - "Database Seed Data Specification"
Cohesion: 0.25
Nodes (7): 1. Roles (`public.Roles`), 2. Resource Types (`public.ResourceTypes`), 3. Subject Categories (`public.SubjectCategories`), 4. Member Categories (`public.MemberCategories`), 5. Library Settings (`public.LibrarySettings`), 6. Initial Manager Account (Controlled Bootstrap — No Hardcoded Password), Database Seed Data Specification

### Community 54 - "CopyValidatorsUnitTests"
Cohesion: 0.39
Nodes (4): Fact, InlineData, Theory, CopyValidatorsUnitTests

### Community 55 - "ReturnValidatorsUnitTests"
Cohesion: 0.36
Nodes (4): Fact, InlineData, Theory, ReturnValidatorsUnitTests

### Community 56 - "Security Foundation"
Cohesion: 0.29
Nodes (6): Authorization Policies, CORS Protection, JWT Bearer Authentication (Preparation Only), Logging Hygiene, Password Hashing, Security Foundation

### Community 57 - "Database Implementation Overview (PostgreSQL)"
Cohesion: 0.29
Nodes (6): 1. Technology Stack, 2. SQL Server → PostgreSQL Type & Syntax Mapping, 3. Project Layout, 4. Technical Corrections Addendum Preserved, 5. Concurrency & Integrity Patterns, Database Implementation Overview (PostgreSQL)

### Community 58 - "CorrelationIdMiddleware"
Cohesion: 0.29
Nodes (5): HttpContext, string, Task, CorrelationIdMiddleware, RequestDelegate

### Community 59 - "LoanItem"
Cohesion: 0.33
Nodes (6): DateOnly, DateTime, ICollection, LoanItem, EntityTypeBuilder, LoanItemConfiguration

### Community 60 - "LoanValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, LoanValidatorsUnitTests

### Community 61 - "RenewalValidatorsUnitTests"
Cohesion: 0.38
Nodes (4): Fact, InlineData, Theory, RenewalValidatorsUnitTests

### Community 62 - ".OnActionExecutionAsync"
Cohesion: 0.33
Nodes (5): ActionExecutingContext, ActionExecutionDelegate, IAsyncActionFilter, Task, FluentValidationFilter

### Community 63 - "AuthorizeOperationFilter"
Cohesion: 0.33
Nodes (4): IOperationFilter, AuthorizeOperationFilter, OpenApiOperation, OperationFilterContext

### Community 64 - ".SendAsync"
Cohesion: 0.40
Nodes (4): CancellationToken, Task, EmailMessage, IEmailSender

### Community 65 - "RenewalRequest"
Cohesion: 0.40
Nodes (5): DateOnly, DateTime, RenewalRequest, EntityTypeBuilder, RenewalRequestConfiguration

### Community 67 - "API Conventions"
Cohesion: 0.40
Nodes (4): API Conventions, Response & Privacy Conventions, Routing, Swagger / OpenAPI

### Community 68 - "Architecture Overview — University Library Management System"
Cohesion: 0.40
Nodes (4): Architecture Overview — University Library Management System, Four Backend Projects, System Architecture Diagram, Technology Stack (Locked)

### Community 69 - "Dependency Rules"
Cohesion: 0.40
Nodes (4): Allowed Project References, Automated Enforcement, Dependency Rules, Forbidden Dependencies

### Community 70 - "LibrarySettings"
Cohesion: 0.50
Nodes (4): DateTime, LibrarySettings, EntityTypeBuilder, LibrarySettingsConfiguration

### Community 71 - "MemberCategory"
Cohesion: 0.50
Nodes (4): ICollection, MemberCategory, EntityTypeBuilder, MemberCategoryConfiguration

### Community 72 - "MemberStatusHistory"
Cohesion: 0.50
Nodes (4): DateTime, MemberStatusHistory, EntityTypeBuilder, MemberStatusHistoryConfiguration

### Community 73 - "ResourceType"
Cohesion: 0.50
Nodes (4): ICollection, ResourceType, EntityTypeBuilder, ResourceTypeConfiguration

### Community 74 - "Backend Foundation Overview"
Cohesion: 0.50
Nodes (3): Backend Foundation Overview, Deliberately Deferred to Business-Module Phases, Foundation Capabilities Delivered

### Community 75 - "Dependency Injection Strategy"
Cohesion: 0.50
Nodes (3): Dependency Injection Strategy, Health Checks Registration, Service Lifetimes

### Community 76 - "Centralized Error Handling"
Cohesion: 0.50
Nodes (3): Centralized Error Handling, Exception → HTTP Status Mapping, Safety Rules

### Community 77 - "Database Constraints and Indexes"
Cohesion: 0.50
Nodes (3): 1. Unique Constraints & Unique Indexes, 2. CHECK Constraints, Database Constraints and Indexes

### Community 78 - "Database Relationships & ER Diagram"
Cohesion: 0.50
Nodes (3): Database Relationships & ER Diagram, Entity-Relationship Diagram (All 18 Tables), Foreign Key Catalog (28 Total)

### Community 80 - ".AddInfrastructure"
Cohesion: 0.50
Nodes (3): IConfiguration, IServiceCollection, DependencyInjection

## Knowledge Gaps
- **119 isolated node(s):** `SeedGraph`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Serilog.AspNetCore (8.0.3)`, `Swashbuckle.AspNetCore (6.9.0)`, `Microsoft.NET.Sdk.Web` (+114 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **40 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `LibraryDbContext` connect `LibraryDbContext` to `.CreateDbContext`, `StaffResponseDto`, `PagedResult`, `ResourceService`, `MemberDetailDto`, `ResourceTypeResponseDto`, `SubjectCategoryResponseDto`, `CopyResponseDto`, `Library.Domain.Constants`, `MemberCategoryResponseDto`, `.List`, `.List`, `DatabaseSchemaIntegrationTests`, `.Update`, `IEntityTypeConfiguration`, `Reservation`, `Member`, `Resource`, `StaffUser`, `Author`, `LoanItem`, `RenewalRequest`, `LibrarySettings`, `MemberCategory`, `MemberStatusHistory`, `ResourceType`?**
  _High betweenness centrality (0.128) - this node is a cross-community bridge._
- **Why does `Library.Domain.Constants` connect `Library.Domain.Constants` to `PagedResult`, `AbstractValidator`, `Library.Application.Interfaces`, `Library.Infrastructure.Services`, `Library.Infrastructure.Data`, `DomainConstants`, `Library.Application.Common`?**
  _High betweenness centrality (0.095) - this node is a cross-community bridge._
- **Why does `Library.Application.Interfaces` connect `Library.Application.Interfaces` to `.SendAsync`, `StaffResponseDto`, `IClock`, `Library.Infrastructure.Services`, `FoundationUnitTests.cs`, `Library.Infrastructure.Data`, `Library.Application.Common`?**
  _High betweenness centrality (0.095) - this node is a cross-community bridge._
- **What connects `SeedGraph`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Serilog.AspNetCore (8.0.3)` to the rest of the system?**
  _119 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `.CreateDbContext` be split into smaller, more focused modules?**
  _Cohesion score 0.06891385767790262 - nodes in this community are weakly interconnected._
- **Should `StaffResponseDto` be split into smaller, more focused modules?**
  _Cohesion score 0.06282271944922548 - nodes in this community are weakly interconnected._
- **Should `BorrowingCheckoutIntegrationTests` be split into smaller, more focused modules?**
  _Cohesion score 0.05693693693693694 - nodes in this community are weakly interconnected._

## Task 13 - Email Notifications and Jobs
- OverdueProcessingService persists daily day-one/every-three-day overdue reminders with PostgreSQL uniqueness protection.
- NotificationDeliveryService sends persisted notification records with a three-attempt cap and target revalidation.
- OverdueProcessingJob, ReservationExpiryJob, and NotificationDispatchJob run in the API host; Task 12 remains owner of reservation expiry/allocation.
- Details: docs/architecture/email-notifications.md. Graphify CLI was unavailable; structural graph output was not regenerated.
