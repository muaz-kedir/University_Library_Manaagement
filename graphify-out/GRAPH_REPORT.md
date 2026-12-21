# Graph Report - .  (2026-12-21)

## Corpus Check
- 142 files · ~0 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 1058 nodes · 2149 edges · 84 communities (75 shown, 9 thin omitted)
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 54 edges (avg confidence: 0.6)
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
- Community 82
- Community 83

## God Nodes (most connected - your core abstractions)
1. `Library.Domain.Constants` - 48 edges
2. `Library.Domain.Entities` - 46 edges
3. `LibraryDbContext` - 33 edges
4. `Library.Application.Interfaces` - 30 edges
5. `StaffResponseDto` - 27 edges
6. `DatabaseSchemaIntegrationTests` - 26 edges
7. `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)` - 22 edges
8. `ResourceTypeResponseDto` - 20 edges
9. `SubjectCategoryResponseDto` - 20 edges
10. `Library.Application.DTOs.Configuration` - 19 edges

## Surprising Connections (you probably didn't know these)
- `Foundation: Health Checks (/health, /health/live, /health/ready)` --checks_readiness_of--> `DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF)`  [EXTRACTED]
  Library.Api/Controllers/HealthController.cs → Architecture-University-Library-Management-System.pdf
- `Cross-Doc Alignment Notes (7 Resolved)` --resolves_email_phone_required--> `Table: Members`  [INFERRED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `Cross-Doc Alignment Notes (7 Resolved)` --maps_lost_missing_condition--> `Table: LoanItems`  [INFERRED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `Cross-Doc Alignment Notes (7 Resolved)` --maps_db_enum_to_ui_label--> `Table: EmailNotifications`  [INFERRED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: System Architecture PDF`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf

## Import Cycles
- None detected.

## Communities (84 total, 9 thin omitted)

### Community 0 - "Community 0"
Cohesion: 0.10
Nodes (30): HttpPut, ActionResult, CancellationToken, HttpGet, HttpPost, HttpPut, ProducesResponseType, Task (+22 more)

### Community 1 - "Community 1"
Cohesion: 0.10
Nodes (31): AbstractValidator, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList (+23 more)

### Community 2 - "Community 2"
Cohesion: 0.14
Nodes (18): Copy1, Copy2, IAsyncLifetime, ICollectionFixture, Fact, string, Task, DatabaseSchemaIntegrationTests (+10 more)

### Community 3 - "Community 3"
Cohesion: 0.14
Nodes (22): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+14 more)

### Community 4 - "Community 4"
Cohesion: 0.14
Nodes (22): ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, HttpPut, IReadOnlyList, ProducesResponseType (+14 more)

### Community 5 - "Community 5"
Cohesion: 0.11
Nodes (20): IWebHostBuilder, JsonSerializerOptions, Program, CancellationToken, IConfiguration, ILogger, LibraryDbContext, string (+12 more)

### Community 6 - "Community 6"
Cohesion: 0.07
Nodes (37): Library.Api, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.11), Library.Application, net8.0, Microsoft.NET.Sdk, Library.Domain, net8.0 (+29 more)

### Community 7 - "Community 7"
Cohesion: 0.08
Nodes (26): DbUpdateException, IExceptionHandler, IFileProvider, IHostEnvironment, InlineData, int, IReadOnlyList, string (+18 more)

### Community 8 - "Community 8"
Cohesion: 0.08
Nodes (23): 10. `public.MemberCategories`, 11. `public.Members`, 12. `public.MemberStatusHistory`, 13. `public.Loans`, 14. `public.LoanItems`, 15. `public.RenewalRequests`, 16. `public.Reservations`, 17. `public.CopyResolutions` (+15 more)

### Community 9 - "Community 9"
Cohesion: 0.14
Nodes (15): ActionResult, Authorize, CancellationToken, HttpGet, HttpPut, ProducesResponseType, Task, DateTime (+7 more)

### Community 10 - "Community 10"
Cohesion: 0.20
Nodes (17): int, string, AccountStatuses, CopyStatuses, DomainConstants, EmailStatuses, EmailTypes, IdTypes (+9 more)

### Community 11 - "Community 11"
Cohesion: 0.30
Nodes (6): HttpClient, Fact, HttpClient, string, Task, AuthAndStaffIntegrationTests

### Community 12 - "Community 12"
Cohesion: 0.13
Nodes (9): Library.Infrastructure.Data.Migrations, ModelBuilder, InitialCreate, InitialCreate, ModelBuilder, LibraryDbContextModelSnapshot, Migration, MigrationBuilder (+1 more)

### Community 13 - "Community 13"
Cohesion: 0.12
Nodes (9): Exception, AppException, ConflictException, ForbiddenException, NotFoundException, IDictionary, RequestValidationException, UnauthorizedAppException (+1 more)

### Community 14 - "Community 14"
Cohesion: 0.17
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 15 - "Community 15"
Cohesion: 0.28
Nodes (4): Library.Application.Interfaces, Library.Api.Extensions, Library.Application.DTOs.Configuration, Library.Api.Controllers

### Community 16 - "Community 16"
Cohesion: 0.16
Nodes (10): IEntityTypeConfiguration, DateTime, ICollection, Resource, ICollection, ResourceType, EntityTypeBuilder, ResourceConfiguration (+2 more)

### Community 17 - "Community 17"
Cohesion: 0.15
Nodes (9): DateTime, ICollection, Copy, DateTime, CopyResolution, EntityTypeBuilder, CopyConfiguration, EntityTypeBuilder (+1 more)

### Community 18 - "Community 18"
Cohesion: 0.15
Nodes (9): DateTime, ICollection, Member, ICollection, MemberCategory, EntityTypeBuilder, MemberCategoryConfiguration, EntityTypeBuilder (+1 more)

### Community 19 - "Community 19"
Cohesion: 0.24
Nodes (15): Module: Circulation, Module: Resolutions, BR-12/13/32: Loan Limit, DueDate Calc & Overdue Block (1 Txn), BR-14/15: Renewal Eligibility & Pending Reservation Block, BR-23: Manager Resolution (Repair, Replace+Archive, Write-off), BR-20/21/22: Good->Avail/Reserved; Damaged/Lost->Manager Queue, Table: Copies, Table: LoanItems (+7 more)

### Community 20 - "Community 20"
Cohesion: 0.16
Nodes (14): Cross-Doc Alignment Notes (7 Resolved), Doc: System Architecture PDF, Doc: Figma UI/UX Prototype, Doc: Mini-SRS PDF (v2.0), Token: Gold #A67828 / Cream #F7EEDD / Bg #F4F6F4, Component: 5 Semantic Status Pill Palettes, Token: Brand Green #174A38 / Sage #E4EFE9, Shell: Staff Workspace + Stepper Wizards (+6 more)

### Community 21 - "Community 21"
Cohesion: 0.20
Nodes (14): Correction 2.5: CK_EmailNotifications_Target + ReminderDate, Correction 2.1: UX_Members_IdType_IdNumber, Correction 2.4: UX_CopyResolutions_ReplacementCopyId, Correction 2.3: Reservations Filtered Unique Indexes, Correction 2.6: CollectionPeriodHours Exact Name, Doc: Logical Schema & Corrections Addendum, Module: Overdue & Notifications, Module: Reservations (+6 more)

### Community 22 - "Community 22"
Cohesion: 0.19
Nodes (5): Library.Application.DTOs.Auth, Library.Tests.Unit, Library.Application.Common, Library.Application.Validators, Library.Application.DTOs.Staff

### Community 23 - "Community 23"
Cohesion: 0.20
Nodes (8): Library.Domain.Entities, ICollection, Author, ResourceAuthor, EntityTypeBuilder, AuthorConfiguration, EntityTypeBuilder, ResourceAuthorConfiguration

### Community 24 - "Community 24"
Cohesion: 0.21
Nodes (10): AuthController, DateTime, StaffResponseDto, LoginRequestDto, LoginResponseDto, StaffTokenValidationResult, CancellationToken, Task (+2 more)

### Community 25 - "Community 25"
Cohesion: 0.19
Nodes (13): Correction 2.2: UX_ResourceAuthors_Resource_AuthorOrder, Module: Public Catalog, Module: Resources & Copies, Role: Public User (Unauthenticated), BR-28/33: Archive w/ Zero Active; Delete Only No-History (Mgr), BR-09/10/11: Unique CopyId, Optional Unique Barcode, Available Only, BR-29/30/34: Active Only, Hide Shelf/CopyId/Barcode, Derived Avail, Table: Authors (+5 more)

### Community 26 - "Community 26"
Cohesion: 0.22
Nodes (13): Module Implemented: Staff Auth & Accounts (US-01, US-02, BR-26, BR-31), Guard: Last Active Manager Row Lock (FOR UPDATE), Tests: 82/82 Passing xUnit Suite, Guard: OnTokenValidated Active Account & Role Check, Module: Auth & Staff, Module: Reports, Role: Library Manager (DB: 'Manager'), BR-26/27/31/37: BCrypt/JWT, Last Manager Guard, HTTP 403 (+5 more)

### Community 27 - "Community 27"
Cohesion: 0.28
Nodes (13): Module Implemented: Configuration & Lookup Data (US-03, US-04, BR-04, BR-18, BR-36), Guard: Block MemberCategory IdType Change With Existing Members, Guard: FluentValidation RenewalAllowed vs MaxRenewals Consistency, DB: PostgreSQL 16 (UniversityLibraryDB, 18 tables, 3NF), Module: Configuration, BR-04/36: Member Category & Config Validation (snapshot at txn), Table: MemberCategories, Table: Resources (+5 more)

### Community 28 - "Community 28"
Cohesion: 0.18
Nodes (13): Foundation: CorrelationIdMiddleware (X-Correlation-Id), Foundation: CORS Policy (UlmsFrontend), Foundation: GlobalExceptionHandler (IExceptionHandler), Foundation: Health Checks (/health, /health/live, /health/ready), Foundation: JWT Options + StaffOnly/ManagerOnly Policies, Foundation: Serilog Structured Logging, Foundation: Swagger / OpenAPI v1 (Dev Only), Foundation: FluentValidationFilter (Auto 400) (+5 more)

### Community 29 - "Community 29"
Cohesion: 0.17
Nodes (11): 1. Prerequisites, 2. Start Local PostgreSQL (Docker Compose), 3. Configure Connection String (Never Commit Secrets), 4. Apply Migrations, 5. Run Idempotent Seed Data, 6. Generate Idempotent SQL Script (Production Review), 7. Reset Development Database Safely, 8. Run PostgreSQL Integration Tests (+3 more)

### Community 30 - "Community 30"
Cohesion: 0.24
Nodes (6): IPasswordHasher, CancellationToken, ILogger, string, Task, AuthenticationService

### Community 31 - "Community 31"
Cohesion: 0.24
Nodes (9): AllowAnonymous, Authorize, ActionResult, Authorize, CancellationToken, HttpGet, HttpPost, ProducesResponseType (+1 more)

### Community 32 - "Community 32"
Cohesion: 0.24
Nodes (6): Library.Domain.Exceptions, Library.Infrastructure, Library.Api.Middleware, Library.Application, IServiceCollection, DependencyInjection

### Community 33 - "Community 33"
Cohesion: 0.40
Nodes (5): JwtBearerEvents, IConfiguration, IHostEnvironment, IServiceCollection, PresentationServiceCollectionExtensions

### Community 34 - "Community 34"
Cohesion: 0.20
Nodes (8): GeneratedTokenResult, IJwtTokenService, int, string, JwtTokenService, JwtTokenSettings, InlineData, Theory

### Community 35 - "Community 35"
Cohesion: 0.33
Nodes (4): Fact, InlineData, Theory, ConfigurationValidatorsUnitTests

### Community 36 - "Community 36"
Cohesion: 0.44
Nodes (3): Library.Application.Exceptions, Library.Infrastructure.Services, Library.Infrastructure.Data

### Community 37 - "Community 37"
Cohesion: 0.22
Nodes (6): DbContext, DbSet, IDesignTimeDbContextFactory, DesignTimeDbContextFactory, ModelBuilder, LibraryDbContext

### Community 38 - "Community 38"
Cohesion: 0.22
Nodes (6): ActionExecutingContext, ActionExecutionDelegate, Library.Api.Filters, IAsyncActionFilter, Task, FluentValidationFilter

### Community 39 - "Community 39"
Cohesion: 0.22
Nodes (7): ControllerBase, ApiControllerBase, HealthController, SettingsController, ILibrarySettingsService, ILogger, LibrarySettingsService

### Community 40 - "Community 40"
Cohesion: 0.42
Nodes (4): Library.Domain.Constants, Library.Infrastructure.Data.Seed, Library.Tests.Fixtures, Library.Tests.Integration

### Community 41 - "Community 41"
Cohesion: 0.25
Nodes (5): Library.Infrastructure.Data.Configurations, DateTime, LibrarySettings, EntityTypeBuilder, LibrarySettingsConfiguration

### Community 42 - "Community 42"
Cohesion: 0.22
Nodes (8): 1. Architecture & Components, 2. JWT Generation & Active-Account Validation, 3. Password Security, 4. Roles & Permissions, 5. REST API Endpoints, 6. Concurrency-Safe Last Active Manager Protection, 7. Testing Coverage, Staff Authentication and Account Management

### Community 43 - "Community 43"
Cohesion: 0.22
Nodes (8): DateOnly, DateTime, TimeZoneInfo, IClock, DateOnly, DateTime, TimeZoneInfo, FixedClock

### Community 44 - "Community 44"
Cohesion: 0.25
Nodes (6): DateOnly, DateTime, ICollection, LoanItem, EntityTypeBuilder, LoanItemConfiguration

### Community 45 - "Community 45"
Cohesion: 0.33
Nodes (3): BCryptPasswordHasher, Fact, AuthAndStaffUnitTests

### Community 46 - "Community 46"
Cohesion: 0.50
Nodes (3): Fact, Task, ApiFoundationIntegrationTests

### Community 47 - "Community 47"
Cohesion: 0.33
Nodes (9): Module: Members, Role: Library Assistant (DB: 'Assistant'), Stakeholder: Registered Library Member, BR-01/02/03: Registered Member & Unique (IdType, IdNumber) + Email, BR-05/06/07/08: Member Status, Unreturned Block & Audit History, Table: Members, Table: MemberStatusHistory, US-09: Register & Update Members (+1 more)

### Community 48 - "Community 48"
Cohesion: 0.25
Nodes (7): 1. Roles (`public.Roles`), 2. Resource Types (`public.ResourceTypes`), 3. Subject Categories (`public.SubjectCategories`), 4. Member Categories (`public.MemberCategories`), 5. Library Settings (`public.LibrarySettings`), 6. Initial Manager Account (Controlled Bootstrap — No Hardcoded Password), Database Seed Data Specification

### Community 49 - "Community 49"
Cohesion: 0.32
Nodes (8): Infra: IClock (Africa/Addis_Ababa, EAT), Job: ReservationExpiryJob (Hourly), Job: OverdueJob (Daily), Layer: Data Access (EF Core 8 + Npgsql + LibraryDbContext), Layer: Application Services (C# + FluentValidation), BR-18/19/35: Collection Window (24h) & Hourly Expiry Job, Integration: MailKit SMTP (Port 587 TLS), US-16: Hold Allocation, Expiry & Collection

### Community 50 - "Community 50"
Cohesion: 0.29
Nodes (5): DateOnly, DateTime, EmailNotification, EntityTypeBuilder, EmailNotificationConfiguration

### Community 51 - "Community 51"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Loan, EntityTypeBuilder, LoanConfiguration

### Community 52 - "Community 52"
Cohesion: 0.29
Nodes (5): DateOnly, DateTime, RenewalRequest, EntityTypeBuilder, RenewalRequestConfiguration

### Community 53 - "Community 53"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, Reservation, EntityTypeBuilder, ReservationConfiguration

### Community 54 - "Community 54"
Cohesion: 0.29
Nodes (5): DateTime, ICollection, StaffUser, EntityTypeBuilder, StaffUserConfiguration

### Community 55 - "Community 55"
Cohesion: 0.29
Nodes (6): Authorization Policies, CORS Protection, JWT Bearer Authentication (Preparation Only), Logging Hygiene, Password Hashing, Security Foundation

### Community 56 - "Community 56"
Cohesion: 0.29
Nodes (6): 1. Technology Stack, 2. SQL Server → PostgreSQL Type & Syntax Mapping, 3. Project Layout, 4. Technical Corrections Addendum Preserved, 5. Concurrency & Integrity Patterns, Database Implementation Overview (PostgreSQL)

### Community 57 - "Community 57"
Cohesion: 0.29
Nodes (5): HttpContext, string, Task, CorrelationIdMiddleware, RequestDelegate

### Community 58 - "Community 58"
Cohesion: 0.33
Nodes (4): DateTime, MemberStatusHistory, EntityTypeBuilder, MemberStatusHistoryConfiguration

### Community 59 - "Community 59"
Cohesion: 0.33
Nodes (4): ICollection, Role, EntityTypeBuilder, RoleConfiguration

### Community 60 - "Community 60"
Cohesion: 0.33
Nodes (4): ICollection, SubjectCategory, EntityTypeBuilder, SubjectCategoryConfiguration

### Community 61 - "Community 61"
Cohesion: 0.33
Nodes (5): Configuration and Lookup Data Management, Key Validation & Data Integrity Rules, REST API Endpoints (`/api/v1`), Tables in Scope, Verification

### Community 62 - "Community 62"
Cohesion: 0.33
Nodes (5): HttpGet, IActionResult, HttpGet, ProducesResponseType, ProducesResponseType

### Community 63 - "Community 63"
Cohesion: 0.33
Nodes (4): IOperationFilter, AuthorizeOperationFilter, OpenApiOperation, OperationFilterContext

### Community 64 - "Community 64"
Cohesion: 0.40
Nodes (4): CancellationToken, Task, EmailMessage, IEmailSender

### Community 66 - "Community 66"
Cohesion: 0.40
Nodes (4): API Conventions, Response & Privacy Conventions, Routing, Swagger / OpenAPI

### Community 67 - "Community 67"
Cohesion: 0.40
Nodes (4): Architecture Overview — University Library Management System, Four Backend Projects, System Architecture Diagram, Technology Stack (Locked)

### Community 68 - "Community 68"
Cohesion: 0.40
Nodes (4): Allowed Project References, Automated Enforcement, Dependency Rules, Forbidden Dependencies

### Community 69 - "Community 69"
Cohesion: 0.50
Nodes (4): DateOnly, DateTime, TimeZoneInfo, SystemClock

### Community 70 - "Community 70"
Cohesion: 0.50
Nodes (3): Backend Foundation Overview, Deliberately Deferred to Business-Module Phases, Foundation Capabilities Delivered

### Community 71 - "Community 71"
Cohesion: 0.50
Nodes (3): Dependency Injection Strategy, Health Checks Registration, Service Lifetimes

### Community 72 - "Community 72"
Cohesion: 0.50
Nodes (3): Centralized Error Handling, Exception → HTTP Status Mapping, Safety Rules

### Community 73 - "Community 73"
Cohesion: 0.50
Nodes (3): 1. Unique Constraints & Unique Indexes, 2. CHECK Constraints, Database Constraints and Indexes

### Community 74 - "Community 74"
Cohesion: 0.50
Nodes (3): Database Relationships & ER Diagram, Entity-Relationship Diagram (All 18 Tables), Foreign Key Catalog (28 Total)

### Community 75 - "Community 75"
Cohesion: 0.50
Nodes (3): IConfiguration, IServiceCollection, DependencyInjection

## Knowledge Gaps
- **135 isolated node(s):** `net8.0`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Microsoft.EntityFrameworkCore.Design (8.0.11)`, `Serilog.AspNetCore (8.0.3)`, `Swashbuckle.AspNetCore (6.9.0)` (+130 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **9 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `LibraryDbContext` connect `Community 37` to `Community 0`, `Community 1`, `Community 2`, `Community 3`, `Community 4`, `Community 16`, `Community 17`, `Community 18`, `Community 23`, `Community 30`, `Community 39`, `Community 41`, `Community 44`, `Community 50`, `Community 51`, `Community 52`, `Community 53`, `Community 54`, `Community 58`, `Community 59`, `Community 60`?**
  _High betweenness centrality (0.121) - this node is a cross-community bridge._
- **Why does `Library.Domain.Constants` connect `Community 40` to `Community 0`, `Community 1`, `Community 10`, `Community 16`, `Community 17`, `Community 18`, `Community 23`, `Community 36`, `Community 38`, `Community 41`, `Community 44`, `Community 50`, `Community 51`, `Community 52`, `Community 53`, `Community 54`, `Community 58`, `Community 59`, `Community 60`?**
  _High betweenness centrality (0.102) - this node is a cross-community bridge._
- **Why does `Library.Application.Interfaces` connect `Community 15` to `Community 64`, `Community 32`, `Community 36`, `Community 38`, `Community 43`, `Community 22`, `Community 30`?**
  _High betweenness centrality (0.071) - this node is a cross-community bridge._
- **What connects `net8.0`, `Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11)`, `Microsoft.EntityFrameworkCore.Design (8.0.11)` to the rest of the system?**
  _135 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Community 0` be split into smaller, more focused modules?**
  _Cohesion score 0.10465819721718088 - nodes in this community are weakly interconnected._
- **Should `Community 1` be split into smaller, more focused modules?**
  _Cohesion score 0.09898242368177614 - nodes in this community are weakly interconnected._
- **Should `Community 2` be split into smaller, more focused modules?**
  _Cohesion score 0.14482029598308668 - nodes in this community are weakly interconnected._