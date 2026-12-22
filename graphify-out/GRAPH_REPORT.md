# Graph Report - /home/muazkedir/Desktop/University_Library_Manaagement  (2026-12-22)

## Corpus Check
- 151 files · ~0 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 1532 nodes · 3543 edges · 115 communities (76 shown, 39 thin omitted)
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 101 edges (avg confidence: 0.79)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `05dd6ce`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- .SeedAsync
- AbstractValidator
- DatabaseSchemaIntegrationTests
- PagedResult
- MemberDetailDto
- AuthAndStaffIntegrationTests
- StaffResponseDto
- CopyResponseDto
- ResourceTypeResponseDto
- SubjectCategoryResponseDto
- MemberCategoryResponseDto
- Library.Domain.Constants
- .List
- .List
- .TryHandleAsync
- IClock
- Library.Application.Interfaces
- .Update
- Group 2: Resource Catalog (6 Tables)
- BorrowingCheckoutIntegrationTests
- Library.Infrastructure.Data
- Library.Application.DTOs.Auth
- Module: Resources & Copies
- Table: StaffUsers
- DomainConstants
- InitialCreate
- AppException
- Table: Copies
- Layer: ASP.NET Core Web API (.NET 8, Kestrel)
- Table: Reservations
- FoundationUnitTests.cs
- Project: Library.Api
- IEntityTypeConfiguration
- Database Migration Guide (PostgreSQL)
- Reservation
- Table: Members
- DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)
- .AddPresentation
- Copy
- Resource
- StaffUser
- CatalogValidatorsUnitTests
- ConfigurationValidatorsUnitTests
- Library.Application.Validators
- MemberValidatorsUnitTests
- LibraryDbContext
- Staff Authentication and Account Management
- Author
- ApiFoundationIntegrationTests
- Database Seed Data Specification
- Job: ReservationExpiryJob (Hourly)
- CopyValidatorsUnitTests
- Security Foundation
- Database Implementation Overview (PostgreSQL)
- CorrelationIdMiddleware
- LoanItem
- LoanValidatorsUnitTests
- RenewalValidatorsUnitTests
- .OnActionExecutionAsync
- ResourceValidationRules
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
1. `Library.Domain.Constants` - 63 edges
2. `Library.Domain.Entities` - 57 edges
3. `Library.Application.Interfaces` - 54 edges
4. `LibraryDbContext` - 39 edges
5. `Library.Application.Common` - 31 edges
6. `Library.Infrastructure.Data` - 30 edges
7. `StaffResponseDto` - 27 edges
8. `Library.Application.Exceptions` - 27 edges
9. `PagedResult` - 26 edges
10. `DatabaseSchemaIntegrationTests` - 26 edges

## Surprising Connections (you probably didn't know these)
- `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)` --checks_readiness_of--> `Foundation: Health Checks (/health, /health/live, /health/ready)`  [EXTRACTED]
  Architecture-University-Library-Management-System.pdf → Library.Api/Controllers/HealthController.cs
- `Table: Members` --resolves_email_phone_required--> `Cross-Doc Alignment Notes (7 Resolved)`  [INFERRED]
  University_Library_Logical_Schema_Revised_Final (1).pdf → GEMINI.md
- `Table: LoanItems` --maps_lost_missing_condition--> `Cross-Doc Alignment Notes (7 Resolved)`  [INFERRED]
  University_Library_Logical_Schema_Revised_Final (1).pdf → GEMINI.md
- `Table: EmailNotifications` --maps_db_enum_to_ui_label--> `Cross-Doc Alignment Notes (7 Resolved)`  [INFERRED]
  University_Library_Logical_Schema_Revised_Final (1).pdf → GEMINI.md
- `Module Implemented: Borrowing & Checkout (US-11, BR-01, BR-04, BR-06, BR-11..13, BR-28, BR-32)` --protects--> `Guard: Deadlock-Free Lock Order (Members FOR UPDATE -> Copies ASC FOR UPDATE)`  [EXTRACTED]
  docs/architecture/borrowing-and-checkout.md → Library.Infrastructure/Services/LoanService.cs

## Import Cycles
- None detected.

## Communities (115 total, 39 thin omitted)

### Community 0 - ".SeedAsync"
Cohesion: 0.05
Nodes (42): IAsyncLifetime, IWebHostBuilder, Program, CancellationToken, IConfiguration, ILogger, LibraryDbContext, string (+34 more)

### Community 1 - "AbstractValidator"
Cohesion: 0.08
Nodes (43): AbstractValidator, HttpDelete, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut (+35 more)

### Community 2 - "DatabaseSchemaIntegrationTests"
Cohesion: 0.09
Nodes (31): Copy1, Copy2, ICollectionFixture, Fact, List, string, Task, DatabaseSchemaIntegrationTests (+23 more)

### Community 3 - "PagedResult"
Cohesion: 0.05
Nodes (48): ControllerBase, ApiControllerBase, ActionResult, CancellationToken, HttpGet, ProducesResponseType, Task, CatalogController (+40 more)

### Community 4 - "MemberDetailDto"
Cohesion: 0.10
Nodes (33): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+25 more)

### Community 5 - "AuthAndStaffIntegrationTests"
Cohesion: 0.07
Nodes (30): AllowAnonymous, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, ProducesResponseType, Task (+22 more)

### Community 6 - "StaffResponseDto"
Cohesion: 0.14
Nodes (22): ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task, StaffController (+14 more)

### Community 7 - "CopyResponseDto"
Cohesion: 0.11
Nodes (27): ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task, CopiesController (+19 more)

### Community 8 - "ResourceTypeResponseDto"
Cohesion: 0.13
Nodes (24): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+16 more)

### Community 9 - "SubjectCategoryResponseDto"
Cohesion: 0.13
Nodes (24): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+16 more)

### Community 10 - "MemberCategoryResponseDto"
Cohesion: 0.11
Nodes (25): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+17 more)

### Community 11 - "Library.Domain.Constants"
Cohesion: 0.11
Nodes (3): Library.Domain.Constants, Library.Domain.Entities, Library.Infrastructure.Data.Configurations

### Community 12 - ".List"
Cohesion: 0.12
Nodes (25): ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task, AuthorsController (+17 more)

### Community 13 - ".List"
Cohesion: 0.12
Nodes (24): ActionResult, CancellationToken, HttpGet, HttpPost, ProducesResponseType, Task, LoansController, DateOnly (+16 more)

### Community 14 - ".TryHandleAsync"
Cohesion: 0.08
Nodes (24): DbUpdateException, IExceptionHandler, IFileProvider, IHostEnvironment, int, IReadOnlyList, string, JwtOptions (+16 more)

### Community 15 - "IClock"
Cohesion: 0.08
Nodes (21): DateOnly, DateTime, TimeZoneInfo, IClock, BCryptPasswordHasher, int, string, JwtTokenService (+13 more)

### Community 16 - "Library.Application.Interfaces"
Cohesion: 0.16
Nodes (8): Library.Application.Interfaces, Library.Api.Extensions, Library.Application.DTOs.Copies, Library.Application.Common, Library.Application.DTOs.Renewals, Library.Api.Controllers, Library.Application.DTOs.Staff, Library.Application.DTOs.Loans

### Community 17 - ".Update"
Cohesion: 0.12
Nodes (20): ActionResult, Authorize, CancellationToken, HttpGet, HttpPut, ProducesResponseType, Task, SettingsController (+12 more)

### Community 18 - "Group 2: Resource Catalog (6 Tables)"
Cohesion: 0.08
Nodes (23): 10. `public.MemberCategories`, 11. `public.Members`, 12. `public.MemberStatusHistory`, 13. `public.Loans`, 14. `public.LoanItems`, 15. `public.RenewalRequests`, 16. `public.Reservations`, 17. `public.CopyResolutions` (+15 more)

### Community 19 - "BorrowingCheckoutIntegrationTests"
Cohesion: 0.23
Nodes (10): CopyIds, Fact, HttpClient, int, JsonSerializerOptions, List, string, Task (+2 more)

### Community 20 - "Library.Infrastructure.Data"
Cohesion: 0.25
Nodes (4): Library.Application.Exceptions, Library.Infrastructure.Services, Library.Application.DTOs.Configuration, Library.Infrastructure.Data

### Community 21 - "Library.Application.DTOs.Auth"
Cohesion: 0.24
Nodes (8): Library.Application.DTOs.Public, Library.Application.DTOs.Authors, Library.Infrastructure.Data.Seed, Library.Application.DTOs.Auth, Library.Tests.Fixtures, Library.Application.DTOs.Members, Library.Tests.Integration, Library.Application.DTOs.Resources

### Community 22 - "Module: Resources & Copies"
Cohesion: 0.16
Nodes (20): Guard: Exact SRS Duplicate Barcode Error + Concurrent 23505 Recovery (BR-10), Module Implemented: Public Catalog, Resources, Authors & Archive (US-05, US-06, US-08, BR-28..30, BR-34), Module Implemented: Physical Copy Management & Permanent Delete (US-07, US-08, BR-09..11, BR-21, BR-27, BR-33), Guard: Public Catalog DTO Projection Hides Private Copy/Shelf/Member/Staff Data (BR-30), Guard: Transactional ResourceAuthors Replace & Contiguous Compaction (Addendum 2.2), Guard: Manager-Only Row-Locked Permanent Delete Requiring Archived & Zero History (BR-27, BR-33), Tests: 217/217 Passing xUnit Suite, Module: Public Catalog (+12 more)

### Community 23 - "Table: StaffUsers"
Cohesion: 0.16
Nodes (19): Correction 2.4: UX_CopyResolutions_ReplacementCopyId, Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31), Guard: Last Active Manager Row Lock (FOR UPDATE), Guard: OnTokenValidated Active Account & Role Check, Module: Auth & Staff, Module: Reports, Module: Resolutions, Role: Library Assistant (DB: 'Assistant') (+11 more)

### Community 24 - "DomainConstants"
Cohesion: 0.20
Nodes (17): int, string, AccountStatuses, CopyStatuses, DomainConstants, EmailStatuses, EmailTypes, IdTypes (+9 more)

### Community 25 - "InitialCreate"
Cohesion: 0.13
Nodes (9): Library.Infrastructure.Data.Migrations, ModelBuilder, InitialCreate, InitialCreate, ModelBuilder, LibraryDbContextModelSnapshot, Migration, MigrationBuilder (+1 more)

### Community 26 - "AppException"
Cohesion: 0.12
Nodes (9): Exception, AppException, ConflictException, ForbiddenException, NotFoundException, IDictionary, RequestValidationException, UnauthorizedAppException (+1 more)

### Community 27 - "Table: Copies"
Cohesion: 0.28
Nodes (15): Module Implemented: Borrowing & Checkout (US-11, BR-01, BR-04, BR-06, BR-11..13, BR-28, BR-32), Guard: Copy Status Must Be Borrowed for Renewal Approval, Guard: Renewal Deadlock-Free Lock Order (Members -> Copies -> LoanItems -> Resources FOR UPDATE), Module Implemented: Loan Renewal & History (US-12, F-11, BR-04, BR-06, BR-14, BR-15, BR-32), Module: Circulation, BR-12/13/32: Loan Limit, DueDate Calc & Overdue Block (1 Txn), BR-14/15: Renewal Eligibility & Pending Reservation Block, BR-20/21/22: Good->Avail/Reserved; Damaged/Lost->Manager Queue (+7 more)

### Community 28 - "Layer: ASP.NET Core Web API (.NET 8, Kestrel)"
Cohesion: 0.16
Nodes (14): Cross-Doc Alignment Notes (7 Resolved), Doc: System Architecture PDF, Doc: Figma UI/UX Prototype, Doc: Mini-SRS PDF (v2.0), Token: Gold #A67828 / Cream #F7EEDD / Bg #F4F6F4, Component: 5 Semantic Status Pill Palettes, Token: Brand Green #174A38 / Sage #E4EFE9, Shell: Staff Workspace + Stepper Wizards (+6 more)

### Community 29 - "Table: Reservations"
Cohesion: 0.20
Nodes (14): Correction 2.2: UX_ResourceAuthors_Resource_AuthorOrder, Correction 2.5: CK_EmailNotifications_Target + ReminderDate, Correction 2.1: UX_Members_IdType_IdNumber, Correction 2.3: Reservations Filtered Unique Indexes, Correction 2.6: CollectionPeriodHours Exact Name, Doc: Logical Schema & Corrections Addendum, Module: Overdue & Notifications, Module: Reservations (+6 more)

### Community 30 - "FoundationUnitTests.cs"
Cohesion: 0.18
Nodes (7): Library.Api.Filters, Library.Domain.Exceptions, Library.Infrastructure, Library.Api.Middleware, Library.Application, IServiceCollection, DependencyInjection

### Community 31 - "Project: Library.Api"
Cohesion: 0.18
Nodes (13): Foundation: CorrelationIdMiddleware (X-Correlation-Id), Foundation: CORS Policy (UlmsFrontend), Foundation: GlobalExceptionHandler (IExceptionHandler), Foundation: Health Checks (/health, /health/live, /health/ready), Foundation: JWT Options + StaffOnly/ManagerOnly Policies, Foundation: Serilog Structured Logging, Foundation: Swagger / OpenAPI v1 (Dev Only), Foundation: FluentValidationFilter (Auto 400) (+5 more)

### Community 32 - "IEntityTypeConfiguration"
Cohesion: 0.19
Nodes (11): IEntityTypeConfiguration, DateTime, ICollection, Loan, DateTime, ICollection, Member, EntityTypeBuilder (+3 more)

### Community 33 - "Database Migration Guide (PostgreSQL)"
Cohesion: 0.17
Nodes (11): 1. Prerequisites, 2. Start Local PostgreSQL (Docker Compose), 3. Configure Connection String (Never Commit Secrets), 4. Apply Migrations, 5. Run Idempotent Seed Data, 6. Generate Idempotent SQL Script (Production Review), 7. Reset Development Database Safely, 8. Run PostgreSQL Integration Tests (+3 more)

### Community 34 - "Reservation"
Cohesion: 0.20
Nodes (10): DateOnly, DateTime, EmailNotification, DateTime, ICollection, Reservation, EntityTypeBuilder, EmailNotificationConfiguration (+2 more)

### Community 35 - "Table: Members"
Cohesion: 0.27
Nodes (11): Guard: Deadlock-Free Lock Order (Members FOR UPDATE -> Copies ASC FOR UPDATE), Guard: Composite (IdType, IdNumber) Uniqueness & Immutable Identity (Addendum 2.1), Module Implemented: Member Management & Status Administration (US-09, US-10, BR-01..03, BR-05, BR-07, BR-08), Guard: Members Row Lock (FOR UPDATE) + Open-Loan Check + Atomic MemberStatusHistory (BR-07, BR-08), Module: Members, BR-01/02/03: Registered Member & Unique (IdType, IdNumber) + Email, BR-05/06/07/08: Member Status, Unreturned Block & Audit History, Table: Members (+3 more)

### Community 36 - "DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)"
Cohesion: 0.33
Nodes (11): Module Implemented: Configuration & Lookup Data (US-03, US-04, BR-04, BR-18, BR-36), Guard: Block MemberCategory IdType Change With Existing Members, DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF), Module: Configuration, BR-04/36: Member Category & Config Validation (snapshot at txn), Table: MemberCategories, Table: ResourceTypes, Table: LibrarySettings (+3 more)

### Community 37 - ".AddPresentation"
Cohesion: 0.40
Nodes (5): JwtBearerEvents, IConfiguration, IHostEnvironment, IServiceCollection, PresentationServiceCollectionExtensions

### Community 38 - "Copy"
Cohesion: 0.22
Nodes (9): DateTime, ICollection, Copy, DateTime, CopyResolution, EntityTypeBuilder, CopyConfiguration, EntityTypeBuilder (+1 more)

### Community 39 - "Resource"
Cohesion: 0.22
Nodes (9): DateTime, ICollection, Resource, ICollection, SubjectCategory, EntityTypeBuilder, ResourceConfiguration, EntityTypeBuilder (+1 more)

### Community 40 - "StaffUser"
Cohesion: 0.22
Nodes (9): ICollection, Role, DateTime, ICollection, StaffUser, EntityTypeBuilder, RoleConfiguration, EntityTypeBuilder (+1 more)

### Community 41 - "CatalogValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, CatalogValidatorsUnitTests

### Community 42 - "ConfigurationValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, ConfigurationValidatorsUnitTests

### Community 43 - "Library.Application.Validators"
Cohesion: 0.31
Nodes (3): Library.Tests.Unit, Library.Application.Validators, LoginRequestValidator

### Community 44 - "MemberValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, MemberValidatorsUnitTests

### Community 45 - "LibraryDbContext"
Cohesion: 0.25
Nodes (6): DbContext, DbSet, IDesignTimeDbContextFactory, DesignTimeDbContextFactory, ModelBuilder, LibraryDbContext

### Community 46 - "Staff Authentication and Account Management"
Cohesion: 0.22
Nodes (8): 1. Architecture & Components, 2. JWT Generation & Active-Account Validation, 3. Password Security, 4. Roles & Permissions, 5. REST API Endpoints, 6. Concurrency-Safe Last Active Manager Protection, 7. Testing Coverage, Staff Authentication and Account Management

### Community 47 - "Author"
Cohesion: 0.28
Nodes (7): ICollection, Author, ResourceAuthor, EntityTypeBuilder, AuthorConfiguration, EntityTypeBuilder, ResourceAuthorConfiguration

### Community 48 - "ApiFoundationIntegrationTests"
Cohesion: 0.50
Nodes (3): Fact, Task, ApiFoundationIntegrationTests

### Community 49 - "Database Seed Data Specification"
Cohesion: 0.25
Nodes (7): 1. Roles (`public.Roles`), 2. Resource Types (`public.ResourceTypes`), 3. Subject Categories (`public.SubjectCategories`), 4. Member Categories (`public.MemberCategories`), 5. Library Settings (`public.LibrarySettings`), 6. Initial Manager Account (Controlled Bootstrap — No Hardcoded Password), Database Seed Data Specification

### Community 50 - "Job: ReservationExpiryJob (Hourly)"
Cohesion: 0.32
Nodes (8): Infra: IClock (Africa/Addis_Ababa, EAT), Job: ReservationExpiryJob (Hourly), Job: OverdueJob (Daily), Layer: Data Access (EF Core 8 + Npgsql + LibraryDbContext), Layer: Application Services (C# + FluentValidation), BR-18/19/35: Collection Window (24h) & Hourly Expiry Job, Integration: MailKit SMTP (Port 587 TLS), US-16: Hold Allocation, Expiry & Collection

### Community 51 - "CopyValidatorsUnitTests"
Cohesion: 0.39
Nodes (4): Fact, InlineData, Theory, CopyValidatorsUnitTests

### Community 52 - "Security Foundation"
Cohesion: 0.29
Nodes (6): Authorization Policies, CORS Protection, JWT Bearer Authentication (Preparation Only), Logging Hygiene, Password Hashing, Security Foundation

### Community 53 - "Database Implementation Overview (PostgreSQL)"
Cohesion: 0.29
Nodes (6): 1. Technology Stack, 2. SQL Server → PostgreSQL Type & Syntax Mapping, 3. Project Layout, 4. Technical Corrections Addendum Preserved, 5. Concurrency & Integrity Patterns, Database Implementation Overview (PostgreSQL)

### Community 54 - "CorrelationIdMiddleware"
Cohesion: 0.29
Nodes (5): HttpContext, string, Task, CorrelationIdMiddleware, RequestDelegate

### Community 55 - "LoanItem"
Cohesion: 0.33
Nodes (6): DateOnly, DateTime, ICollection, LoanItem, EntityTypeBuilder, LoanItemConfiguration

### Community 56 - "LoanValidatorsUnitTests"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, LoanValidatorsUnitTests

### Community 57 - "RenewalValidatorsUnitTests"
Cohesion: 0.38
Nodes (4): Fact, InlineData, Theory, RenewalValidatorsUnitTests

### Community 58 - ".OnActionExecutionAsync"
Cohesion: 0.33
Nodes (5): ActionExecutingContext, ActionExecutionDelegate, IAsyncActionFilter, Task, FluentValidationFilter

### Community 59 - "ResourceValidationRules"
Cohesion: 0.40
Nodes (3): GeneratedRegex, ResourceValidationRules, Regex

### Community 60 - "AuthorizeOperationFilter"
Cohesion: 0.33
Nodes (4): IOperationFilter, AuthorizeOperationFilter, OpenApiOperation, OperationFilterContext

### Community 61 - ".SendAsync"
Cohesion: 0.40
Nodes (4): CancellationToken, Task, EmailMessage, IEmailSender

### Community 62 - "RenewalRequest"
Cohesion: 0.40
Nodes (5): DateOnly, DateTime, RenewalRequest, EntityTypeBuilder, RenewalRequestConfiguration

### Community 64 - "API Conventions"
Cohesion: 0.40
Nodes (4): API Conventions, Response & Privacy Conventions, Routing, Swagger / OpenAPI

### Community 65 - "Architecture Overview — University Library Management System"
Cohesion: 0.40
Nodes (4): Architecture Overview — University Library Management System, Four Backend Projects, System Architecture Diagram, Technology Stack (Locked)

### Community 66 - "Dependency Rules"
Cohesion: 0.40
Nodes (4): Allowed Project References, Automated Enforcement, Dependency Rules, Forbidden Dependencies

### Community 67 - "LibrarySettings"
Cohesion: 0.50
Nodes (4): DateTime, LibrarySettings, EntityTypeBuilder, LibrarySettingsConfiguration

### Community 68 - "MemberCategory"
Cohesion: 0.50
Nodes (4): ICollection, MemberCategory, EntityTypeBuilder, MemberCategoryConfiguration

### Community 69 - "MemberStatusHistory"
Cohesion: 0.50
Nodes (4): DateTime, MemberStatusHistory, EntityTypeBuilder, MemberStatusHistoryConfiguration

### Community 70 - "ResourceType"
Cohesion: 0.50
Nodes (4): ICollection, ResourceType, EntityTypeBuilder, ResourceTypeConfiguration

### Community 71 - "Backend Foundation Overview"
Cohesion: 0.50
Nodes (3): Backend Foundation Overview, Deliberately Deferred to Business-Module Phases, Foundation Capabilities Delivered

### Community 72 - "Dependency Injection Strategy"
Cohesion: 0.50
Nodes (3): Dependency Injection Strategy, Health Checks Registration, Service Lifetimes

### Community 73 - "Centralized Error Handling"
Cohesion: 0.50
Nodes (3): Centralized Error Handling, Exception → HTTP Status Mapping, Safety Rules

### Community 74 - "Database Constraints and Indexes"
Cohesion: 0.50
Nodes (3): 1. Unique Constraints & Unique Indexes, 2. CHECK Constraints, Database Constraints and Indexes

### Community 75 - "Database Relationships & ER Diagram"
Cohesion: 0.50
Nodes (3): Database Relationships & ER Diagram, Entity-Relationship Diagram (All 18 Tables), Foreign Key Catalog (28 Total)

### Community 76 - ".AddInfrastructure"
Cohesion: 0.50
Nodes (3): IConfiguration, IServiceCollection, DependencyInjection

## Knowledge Gaps
- **119 isolated node(s):** `SeedGraph`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Serilog.AspNetCore (8.0.3)`, `Swashbuckle.AspNetCore (6.9.0)`, `Microsoft.NET.Sdk.Web` (+114 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **39 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `LibraryDbContext` connect `LibraryDbContext` to `AbstractValidator`, `DatabaseSchemaIntegrationTests`, `PagedResult`, `MemberDetailDto`, `AuthAndStaffIntegrationTests`, `StaffResponseDto`, `CopyResponseDto`, `ResourceTypeResponseDto`, `SubjectCategoryResponseDto`, `MemberCategoryResponseDto`, `Library.Domain.Constants`, `.List`, `.List`, `.Update`, `IEntityTypeConfiguration`, `Reservation`, `Copy`, `Resource`, `StaffUser`, `Author`, `LoanItem`, `RenewalRequest`, `LibrarySettings`, `MemberCategory`, `MemberStatusHistory`, `ResourceType`?**
  _High betweenness centrality (0.111) - this node is a cross-community bridge._
- **Why does `Library.Domain.Constants` connect `Library.Domain.Constants` to `AbstractValidator`, `PagedResult`, `MemberDetailDto`, `CopyResponseDto`, `MemberCategoryResponseDto`, `Library.Infrastructure.Data`, `Library.Application.DTOs.Auth`, `DomainConstants`, `FoundationUnitTests.cs`?**
  _High betweenness centrality (0.096) - this node is a cross-community bridge._
- **Why does `Library.Application.Interfaces` connect `Library.Application.Interfaces` to `AuthAndStaffIntegrationTests`, `ResourceTypeResponseDto`, `SubjectCategoryResponseDto`, `MemberCategoryResponseDto`, `Library.Application.Validators`, `IClock`, `.Update`, `Library.Infrastructure.Data`, `Library.Application.DTOs.Auth`, `.SendAsync`, `FoundationUnitTests.cs`?**
  _High betweenness centrality (0.077) - this node is a cross-community bridge._
- **What connects `SeedGraph`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Serilog.AspNetCore (8.0.3)` to the rest of the system?**
  _119 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `.SeedAsync` be split into smaller, more focused modules?**
  _Cohesion score 0.051425213047311194 - nodes in this community are weakly interconnected._
- **Should `AbstractValidator` be split into smaller, more focused modules?**
  _Cohesion score 0.08114248620577734 - nodes in this community are weakly interconnected._
- **Should `DatabaseSchemaIntegrationTests` be split into smaller, more focused modules?**
  _Cohesion score 0.08685446009389672 - nodes in this community are weakly interconnected._