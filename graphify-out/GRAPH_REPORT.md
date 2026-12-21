# Graph Report - .  (2026-12-21)

## Corpus Check
- 166 files · ~0 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 1323 nodes · 2913 edges · 82 communities (74 shown, 8 thin omitted)
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 75 edges (avg confidence: 0.79)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Community 0
- Community 1
- Community 2
- Community 3
- Community 4
- Community 5
- Community 6
- Community 7
- Community 8
- Community 9
- Community 10
- Community 11
- Community 12
- Community 13
- Community 14
- Community 15
- Community 16
- Community 17
- Community 18
- Community 19
- Community 20
- Community 21
- Community 22
- Community 23
- Community 24
- Community 25
- Community 26
- Community 27
- Community 28
- Community 29
- Community 30
- Community 31
- Community 32
- Community 33
- Community 34
- Community 35
- Community 36
- Community 37
- Community 38
- Community 39
- Community 40
- Community 41
- Community 42
- Community 43
- Community 44
- Community 45
- Community 46
- Community 47
- Community 48
- Community 49
- Community 50
- Community 51
- Community 52
- Community 53
- Community 54
- Community 55
- Community 56
- Community 57
- Community 58
- Community 59
- Community 60
- Community 61
- Community 62
- Community 63
- Community 64
- Community 65
- Community 66
- Community 67
- Community 68
- Community 69
- Community 70
- Community 71
- Community 72
- Community 73
- Community 74
- Community 75
- Community 76
- Community 77
- Community 78
- Community 79
- Community 80
- Community 81

## God Nodes (most connected - your core abstractions)
1. `Library.Domain.Constants` - 55 edges
2. `Library.Domain.Entities` - 51 edges
3. `Library.Application.Interfaces` - 42 edges
4. `LibraryDbContext` - 37 edges
5. `StaffResponseDto` - 27 edges
6. `DatabaseSchemaIntegrationTests` - 26 edges
7. `Library.Infrastructure.Data` - 24 edges
8. `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)` - 22 edges
9. `Library.Application.Exceptions` - 21 edges
10. `ResourceTypeResponseDto` - 20 edges

## Surprising Connections (you probably didn't know these)
- `Foundation: Health Checks (/health, /health/live, /health/ready)` --checks_readiness_of--> `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)`  [EXTRACTED]
  Library.Api/Controllers/HealthController.cs → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: System Architecture PDF`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Mini-SRS PDF (v2.0)`  [EXTRACTED]
  GEMINI.md → Mini-SRS-University-Library-Management-System-with-Cover.pdf
- `University Library Management System (ULMS)` --implemented_with--> `Layer: ASP.NET Core Web API (.NET 8, Kestrel)`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --implemented_by--> `Project: Library.Api`  [EXTRACTED]
  GEMINI.md → Library.Api/Library.Api.csproj

## Import Cycles
- None detected.

## Communities (82 total, 8 thin omitted)

### Community 0 - "Community 0"
Cohesion: 0.09
Nodes (37): HttpDelete, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IActionResult (+29 more)

### Community 1 - "Community 1"
Cohesion: 0.11
Nodes (28): HttpPut, ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task (+20 more)

### Community 2 - "Community 2"
Cohesion: 0.10
Nodes (32): AbstractValidator, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList (+24 more)

### Community 3 - "Community 3"
Cohesion: 0.08
Nodes (25): HttpClient, IAsyncLifetime, ICollectionFixture, IWebHostBuilder, Program, IDictionary, string, ApiFoundationFactory (+17 more)

### Community 4 - "Community 4"
Cohesion: 0.11
Nodes (27): ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task, CopiesController (+19 more)

### Community 5 - "Community 5"
Cohesion: 0.14
Nodes (22): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+14 more)

### Community 6 - "Community 6"
Cohesion: 0.11
Nodes (3): Library.Domain.Constants, Library.Domain.Entities, Library.Infrastructure.Data.Configurations

### Community 7 - "Community 7"
Cohesion: 0.12
Nodes (25): ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task, AuthorsController (+17 more)

### Community 8 - "Community 8"
Cohesion: 0.07
Nodes (37): Library.Api, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.11), Library.Application, net8.0, Microsoft.NET.Sdk, Library.Domain, net8.0 (+29 more)

### Community 9 - "Community 9"
Cohesion: 0.08
Nodes (27): ControllerBase, HttpGet, IActionResult, ApiControllerBase, ActionResult, CancellationToken, HttpGet, ProducesResponseType (+19 more)

### Community 10 - "Community 10"
Cohesion: 0.08
Nodes (26): DbUpdateException, IExceptionHandler, IFileProvider, IHostEnvironment, InlineData, int, IReadOnlyList, string (+18 more)

### Community 11 - "Community 11"
Cohesion: 0.13
Nodes (22): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+14 more)

### Community 12 - "Community 12"
Cohesion: 0.21
Nodes (12): Copy1, Copy2, Fact, string, Task, DatabaseSchemaIntegrationTests, SeedGraph, List (+4 more)

### Community 13 - "Community 13"
Cohesion: 0.16
Nodes (15): JsonSerializerOptions, CancellationToken, IConfiguration, ILogger, LibraryDbContext, string, Task, DatabaseSeeder (+7 more)

### Community 14 - "Community 14"
Cohesion: 0.19
Nodes (6): Library.Application.Interfaces, Library.Application.Exceptions, Library.Infrastructure.Services, Library.Application.DTOs.Configuration, Library.Application.DTOs.Staff, Library.Infrastructure.Data

### Community 15 - "Community 15"
Cohesion: 0.10
Nodes (23): IEntityTypeConfiguration, DateTime, ICollection, Copy, DateTime, CopyResolution, DateTime, ICollection (+15 more)

### Community 16 - "Community 16"
Cohesion: 0.12
Nodes (20): ActionResult, Authorize, CancellationToken, HttpGet, HttpPut, ProducesResponseType, Task, SettingsController (+12 more)

### Community 17 - "Community 17"
Cohesion: 0.08
Nodes (23): 10. `public.MemberCategories`, 11. `public.Members`, 12. `public.MemberStatusHistory`, 13. `public.Loans`, 14. `public.LoanItems`, 15. `public.RenewalRequests`, 16. `public.Reservations`, 17. `public.CopyResolutions` (+15 more)

### Community 18 - "Community 18"
Cohesion: 0.15
Nodes (22): External: USB Barcode Scanner, Security: JWT + BCrypt + Role Policies, Infra: Web Server (IIS / Nginx, HTTPS 443), Layer: ASP.NET Core Web API (.NET 8, Kestrel), Layer: React SPA (Vite + Router + Axios), Module: Auth & Staff, Module: Members, Module: Overdue & Notifications (+14 more)

### Community 19 - "Community 19"
Cohesion: 0.19
Nodes (7): Library.Application.DTOs.Public, Library.Application.DTOs.Authors, Library.Infrastructure.Data.Seed, Library.Application.DTOs.Auth, Library.Tests.Fixtures, Library.Tests.Integration, Library.Application.DTOs.Resources

### Community 20 - "Community 20"
Cohesion: 0.17
Nodes (7): Library.Api.Extensions, Library.Application.Common, Library.Api.Controllers, string, AuthorizationPolicies, string, CorsOptions

### Community 21 - "Community 21"
Cohesion: 0.19
Nodes (18): Guard: Exact SRS Duplicate Barcode Error + Concurrent 23505 Recovery (BR-10), Module Implemented: Public Catalog, Resources, Authors & Archive (US-05, US-06, US-08, BR-28..30, BR-34), Module Implemented: Physical Copy Management & Permanent Delete (US-07, US-08, BR-09..11, BR-21, BR-27, BR-33), Guard: Public Catalog DTO Projection Hides Private Copy/Shelf/Member/Staff Data (BR-30), Guard: Transactional ResourceAuthors Replace & Contiguous Compaction (Addendum 2.2), Guard: Manager-Only Row-Locked Permanent Delete Requiring Archived & Zero History (BR-27, BR-33), Tests: 135/135 Passing xUnit Suite, Module: Public Catalog (+10 more)

### Community 22 - "Community 22"
Cohesion: 0.20
Nodes (17): int, string, AccountStatuses, CopyStatuses, DomainConstants, EmailStatuses, EmailTypes, IdTypes (+9 more)

### Community 23 - "Community 23"
Cohesion: 0.14
Nodes (15): DateOnly, DateTime, EmailNotification, DateTime, ICollection, Member, DateTime, ICollection (+7 more)

### Community 24 - "Community 24"
Cohesion: 0.12
Nodes (16): Correction 2.2: UX_ResourceAuthors_Resource_AuthorOrder, Correction 2.5: CK_EmailNotifications_Target + ReminderDate, Correction 2.1: UX_Members_IdType_IdNumber, Correction 2.4: UX_CopyResolutions_ReplacementCopyId, Correction 2.3: Reservations Filtered Unique Indexes, Correction 2.6: CollectionPeriodHours Exact Name, Doc: System Architecture PDF, Doc: Figma UI/UX Prototype (+8 more)

### Community 25 - "Community 25"
Cohesion: 0.13
Nodes (9): Library.Infrastructure.Data.Migrations, ModelBuilder, InitialCreate, InitialCreate, ModelBuilder, LibraryDbContextModelSnapshot, Migration, MigrationBuilder (+1 more)

### Community 26 - "Community 26"
Cohesion: 0.12
Nodes (9): Exception, AppException, ConflictException, ForbiddenException, NotFoundException, IDictionary, RequestValidationException, UnauthorizedAppException (+1 more)

### Community 27 - "Community 27"
Cohesion: 0.17
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 28 - "Community 28"
Cohesion: 0.15
Nodes (13): DateTime, LibrarySettings, DateTime, MemberStatusHistory, DateTime, ICollection, StaffUser, EntityTypeBuilder (+5 more)

### Community 29 - "Community 29"
Cohesion: 0.31
Nodes (15): Cross-Doc Alignment Notes (7 Resolved), Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31), Guard: Last Active Manager Row Lock (FOR UPDATE), Guard: OnTokenValidated Active Account & Role Check, DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF), BR-12/13/32: Loan Limit, DueDate Calc & Overdue Block (1 Txn), Table: EmailNotifications, Table: LoanItems (+7 more)

### Community 30 - "Community 30"
Cohesion: 0.28
Nodes (7): Fact, HttpClient, int, JsonSerializerOptions, string, Task, CopyManagementIntegrationTests

### Community 31 - "Community 31"
Cohesion: 0.16
Nodes (10): DbContext, DbSet, IDesignTimeDbContextFactory, ICollection, MemberCategory, EntityTypeBuilder, MemberCategoryConfiguration, DesignTimeDbContextFactory (+2 more)

### Community 32 - "Community 32"
Cohesion: 0.21
Nodes (10): AuthController, DateTime, StaffResponseDto, LoginRequestDto, LoginResponseDto, StaffTokenValidationResult, CancellationToken, Task (+2 more)

### Community 33 - "Community 33"
Cohesion: 0.18
Nodes (11): DateOnly, DateTime, ICollection, LoanItem, DateOnly, DateTime, RenewalRequest, EntityTypeBuilder (+3 more)

### Community 34 - "Community 34"
Cohesion: 0.21
Nodes (13): Module: Circulation, Module: Resolutions, BR-09/10/11: Unique CopyId, Optional Unique Barcode, Available Only, BR-14/15: Renewal Eligibility & Pending Reservation Block, BR-23: Manager Resolution (Repair, Replace+Archive, Write-off), BR-20/21/22: Good->Avail/Reserved; Damaged/Lost->Manager Queue, Table: Copies, Table: CopyResolutions (+5 more)

### Community 35 - "Community 35"
Cohesion: 0.17
Nodes (11): 1. Prerequisites, 2. Start Local PostgreSQL (Docker Compose), 3. Configure Connection String (Never Commit Secrets), 4. Apply Migrations, 5. Run Idempotent Seed Data, 6. Generate Idempotent SQL Script (Production Review), 7. Reset Development Database Safely, 8. Run PostgreSQL Integration Tests (+3 more)

### Community 36 - "Community 36"
Cohesion: 0.20
Nodes (12): Foundation: CorrelationIdMiddleware (X-Correlation-Id), Foundation: CORS Policy (UlmsFrontend), Foundation: GlobalExceptionHandler (IExceptionHandler), Foundation: Health Checks (/health, /health/live, /health/ready), Foundation: JWT Options + StaffOnly/ManagerOnly Policies, Foundation: Serilog Structured Logging, Foundation: Swagger / OpenAPI v1 (Dev Only), Foundation: FluentValidationFilter (Auto 400) (+4 more)

### Community 37 - "Community 37"
Cohesion: 0.24
Nodes (6): IPasswordHasher, CancellationToken, ILogger, string, Task, AuthenticationService

### Community 38 - "Community 38"
Cohesion: 0.24
Nodes (9): AllowAnonymous, Authorize, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, ProducesResponseType (+1 more)

### Community 39 - "Community 39"
Cohesion: 0.22
Nodes (11): Infra: IClock (Africa/Addis_Ababa, EAT), Job: ReservationExpiryJob (Hourly), Job: OverdueJob (Daily), Layer: Data Access (EF Core 8 + Npgsql + LibraryDbContext), Layer: Application Services (C# + FluentValidation), Stakeholder: Registered Library Member, BR-18/19/35: Collection Window (24h) & Hourly Expiry Job, BR-24/25: Daily Overdue (No Fines), Day 1 & q3d Email, Max 3 Retries (+3 more)

### Community 40 - "Community 40"
Cohesion: 0.40
Nodes (5): JwtBearerEvents, IConfiguration, IHostEnvironment, IServiceCollection, PresentationServiceCollectionExtensions

### Community 41 - "Community 41"
Cohesion: 0.20
Nodes (8): GeneratedTokenResult, IJwtTokenService, int, string, JwtTokenService, JwtTokenSettings, InlineData, Theory

### Community 42 - "Community 42"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, CatalogValidatorsUnitTests

### Community 43 - "Community 43"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, ConfigurationValidatorsUnitTests

### Community 44 - "Community 44"
Cohesion: 0.27
Nodes (5): Library.Api.Filters, Library.Domain.Exceptions, Library.Infrastructure, Library.Api.Middleware, Library.Application

### Community 45 - "Community 45"
Cohesion: 0.31
Nodes (10): Module Implemented: Configuration & Lookup Data (US-03, US-04, BR-04, BR-18, BR-36), Guard: Block MemberCategory IdType Change With Existing Members, Module: Configuration, BR-04/36: Member Category & Config Validation (snapshot at txn), Table: MemberCategories, Table: ResourceTypes, Table: LibrarySettings, Table: SubjectCategories (+2 more)

### Community 46 - "Community 46"
Cohesion: 0.28
Nodes (3): Library.Application.DTOs.Copies, Library.Tests.Unit, Library.Application.Validators

### Community 47 - "Community 47"
Cohesion: 0.22
Nodes (8): 1. Architecture & Components, 2. JWT Generation & Active-Account Validation, 3. Password Security, 4. Roles & Permissions, 5. REST API Endpoints, 6. Concurrency-Safe Last Active Manager Protection, 7. Testing Coverage, Staff Authentication and Account Management

### Community 48 - "Community 48"
Cohesion: 0.22
Nodes (8): DateOnly, DateTime, TimeZoneInfo, IClock, DateOnly, DateTime, TimeZoneInfo, FixedClock

### Community 49 - "Community 49"
Cohesion: 0.28
Nodes (7): ICollection, Author, ResourceAuthor, EntityTypeBuilder, AuthorConfiguration, EntityTypeBuilder, ResourceAuthorConfiguration

### Community 50 - "Community 50"
Cohesion: 0.33
Nodes (3): BCryptPasswordHasher, Fact, AuthAndStaffUnitTests

### Community 51 - "Community 51"
Cohesion: 0.50
Nodes (3): Fact, Task, ApiFoundationIntegrationTests

### Community 52 - "Community 52"
Cohesion: 0.25
Nodes (7): 1. Roles (`public.Roles`), 2. Resource Types (`public.ResourceTypes`), 3. Subject Categories (`public.SubjectCategories`), 4. Member Categories (`public.MemberCategories`), 5. Library Settings (`public.LibrarySettings`), 6. Initial Manager Account (Controlled Bootstrap — No Hardcoded Password), Database Seed Data Specification

### Community 53 - "Community 53"
Cohesion: 0.39
Nodes (4): Fact, InlineData, Theory, CopyValidatorsUnitTests

### Community 54 - "Community 54"
Cohesion: 0.29
Nodes (6): Authorization Policies, CORS Protection, JWT Bearer Authentication (Preparation Only), Logging Hygiene, Password Hashing, Security Foundation

### Community 55 - "Community 55"
Cohesion: 0.29
Nodes (6): 1. Technology Stack, 2. SQL Server → PostgreSQL Type & Syntax Mapping, 3. Project Layout, 4. Technical Corrections Addendum Preserved, 5. Concurrency & Integrity Patterns, Database Implementation Overview (PostgreSQL)

### Community 56 - "Community 56"
Cohesion: 0.29
Nodes (5): HttpContext, string, Task, CorrelationIdMiddleware, RequestDelegate

### Community 57 - "Community 57"
Cohesion: 0.33
Nodes (5): ActionExecutingContext, ActionExecutionDelegate, IAsyncActionFilter, Task, FluentValidationFilter

### Community 58 - "Community 58"
Cohesion: 0.33
Nodes (5): API Endpoints (`/api/v1`), Copy Entity & Database Relationships, Key Rules Implemented, Physical Copy Management, Resource Archiving, and Permanent Deletion, Verification

### Community 59 - "Community 59"
Cohesion: 0.40
Nodes (3): GeneratedRegex, ResourceValidationRules, Regex

### Community 60 - "Community 60"
Cohesion: 0.33
Nodes (4): IOperationFilter, AuthorizeOperationFilter, OpenApiOperation, OperationFilterContext

### Community 61 - "Community 61"
Cohesion: 0.40
Nodes (4): CancellationToken, Task, EmailMessage, IEmailSender

### Community 62 - "Community 62"
Cohesion: 0.40
Nodes (5): DateTime, ICollection, Loan, EntityTypeBuilder, LoanConfiguration

### Community 64 - "Community 64"
Cohesion: 0.40
Nodes (4): API Conventions, Response & Privacy Conventions, Routing, Swagger / OpenAPI

### Community 65 - "Community 65"
Cohesion: 0.40
Nodes (4): Architecture Overview — University Library Management System, Four Backend Projects, System Architecture Diagram, Technology Stack (Locked)

### Community 66 - "Community 66"
Cohesion: 0.40
Nodes (4): Allowed Project References, Automated Enforcement, Dependency Rules, Forbidden Dependencies

### Community 67 - "Community 67"
Cohesion: 0.50
Nodes (4): ICollection, Role, EntityTypeBuilder, RoleConfiguration

### Community 68 - "Community 68"
Cohesion: 0.50
Nodes (4): DateOnly, DateTime, TimeZoneInfo, SystemClock

### Community 69 - "Community 69"
Cohesion: 0.50
Nodes (3): Backend Foundation Overview, Deliberately Deferred to Business-Module Phases, Foundation Capabilities Delivered

### Community 70 - "Community 70"
Cohesion: 0.50
Nodes (3): Dependency Injection Strategy, Health Checks Registration, Service Lifetimes

### Community 71 - "Community 71"
Cohesion: 0.50
Nodes (3): Centralized Error Handling, Exception → HTTP Status Mapping, Safety Rules

### Community 72 - "Community 72"
Cohesion: 0.50
Nodes (3): 1. Unique Constraints & Unique Indexes, 2. CHECK Constraints, Database Constraints and Indexes

### Community 73 - "Community 73"
Cohesion: 0.50
Nodes (3): Database Relationships & ER Diagram, Entity-Relationship Diagram (All 18 Tables), Foreign Key Catalog (28 Total)

### Community 75 - "Community 75"
Cohesion: 0.50
Nodes (3): IConfiguration, IServiceCollection, DependencyInjection

## Knowledge Gaps
- **138 isolated node(s):** `net8.0`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Microsoft.EntityFrameworkCore.Design (8.0.11)`, `Serilog.AspNetCore (8.0.3)`, `Swashbuckle.AspNetCore (6.9.0)` (+133 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **8 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `LibraryDbContext` connect `Community 31` to `Community 0`, `Community 1`, `Community 2`, `Community 4`, `Community 5`, `Community 6`, `Community 7`, `Community 9`, `Community 11`, `Community 12`, `Community 15`, `Community 16`, `Community 23`, `Community 28`, `Community 33`, `Community 37`, `Community 49`, `Community 62`, `Community 67`?**
  _High betweenness centrality (0.123) - this node is a cross-community bridge._
- **Why does `Library.Domain.Constants` connect `Community 6` to `Community 1`, `Community 2`, `Community 44`, `Community 46`, `Community 14`, `Community 19`, `Community 22`?**
  _High betweenness centrality (0.106) - this node is a cross-community bridge._
- **Why does `Library.Application.Exceptions` connect `Community 14` to `Community 26`, `Community 20`, `Community 44`?**
  _High betweenness centrality (0.064) - this node is a cross-community bridge._
- **What connects `net8.0`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Microsoft.EntityFrameworkCore.Design (8.0.11)` to the rest of the system?**
  _138 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Community 0` be split into smaller, more focused modules?**
  _Cohesion score 0.09056316590563165 - nodes in this community are weakly interconnected._
- **Should `Community 1` be split into smaller, more focused modules?**
  _Cohesion score 0.11313131313131314 - nodes in this community are weakly interconnected._
- **Should `Community 2` be split into smaller, more focused modules?**
  _Cohesion score 0.10159651669085631 - nodes in this community are weakly interconnected._