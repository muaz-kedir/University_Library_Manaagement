# Graph Report - /home/muazkedir/Desktop/University_Library_Manaagement  (2026-12-21)

## Corpus Check
- 4 files · ~3,978 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 93 nodes · 202 edges · 8 communities
- Extraction: 99% EXTRACTED · 1% INFERRED · 0% AMBIGUOUS · INFERRED: 3 edges (avg confidence: 0.5)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `9362a7a`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Catalog, Copies & Resolutions Schema
- Reservations, Queue & Hold Emails
- Members, Categories & Audit History
- Auth, Staff RBAC & Reports
- Circulation: Loans, Renewals & Returns
- Architecture, React SPA & Design System
- Background Jobs, Timezone & Email Delivery
- Module: Resolutions

## God Nodes (most connected - your core abstractions)
1. `DB: SQL Server (UniversityLibrary, 18 tables, 3NF)` - 20 edges
2. `Layer: ASP.NET Core Web API (.NET 8, Kestrel)` - 15 edges
3. `Module: Circulation` - 12 edges
4. `Table: Copies` - 12 edges
5. `Table: LoanItems` - 12 edges
6. `Table: Members` - 11 edges
7. `Table: Reservations` - 11 edges
8. `Role: Library Assistant (DB: 'Assistant')` - 10 edges
9. `Module: Resources & Copies` - 10 edges
10. `Module: Reservations` - 10 edges
11. `Table: StaffUsers` - 10 edges
12. `Role: Library Manager (DB: 'Manager')` - 9 edges

## Surprising Connections (you probably didn't know these)
- `Cross-Doc Alignment Notes (7 Resolved)` --resolves_email_phone_required--> `Table: Members`  [INFERRED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `Cross-Doc Alignment Notes (7 Resolved)` --maps_lost_missing_condition--> `Table: LoanItems`  [INFERRED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `Cross-Doc Alignment Notes (7 Resolved)` --maps_db_enum_to_ui_label--> `Table: EmailNotifications`  [INFERRED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: System Architecture PDF`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Logical Schema & Corrections Addendum`  [EXTRACTED]
  GEMINI.md → University_Library_Logical_Schema_Revised_Final (1).pdf
- `University Library Management System (ULMS)` --documented_by--> `Doc: Mini-SRS PDF (v2.0)`  [EXTRACTED]
  GEMINI.md → Mini-SRS-University-Library-Management-System-with-Cover.pdf
- `University Library Management System (ULMS)` --implemented_with--> `Layer: ASP.NET Core Web API (.NET 8, Kestrel)`  [EXTRACTED]
  GEMINI.md → Architecture-University-Library-Management-System.pdf
- `Layer: React SPA (Vite + Router + Axios)` --styled_by--> `Design System: Haramaya ULMS (Figma)`  [EXTRACTED]
  Architecture-University-Library-Management-System.pdf → GEMINI.md

## Import Cycles
- None detected.

## Communities (8 total, 0 thin omitted)

### Community 0 - "Catalog, Copies & Resolutions Schema"
Cohesion: 0.22
Nodes (17): DB: SQL Server (UniversityLibrary, 18 tables, 3NF), Module: Public Catalog, Module: Resources & Copies, Role: Public User (Unauthenticated), BR-28/33: Archive w/ Zero Active; Delete Only No-History (Mgr), BR-09/10/11: Unique CopyId, Optional Unique Barcode, Available Only, BR-29/30/34: Active Only, Hide Shelf/CopyId/Barcode, Derived Avail, Table: Authors (+9 more)

### Community 1 - "Reservations, Queue & Hold Emails"
Cohesion: 0.19
Nodes (15): Correction 2.2: UX_ResourceAuthors_Resource_AuthorOrder, Correction 2.5: CK_EmailNotifications_Target + ReminderDate, Correction 2.1: UX_Members_IdType_IdNumber, Correction 2.3: Reservations Filtered Unique Indexes, Correction 2.6: CollectionPeriodHours Exact Name, Doc: Logical Schema & Corrections Addendum, Module: Overdue & Notifications, Module: Reservations (+7 more)

### Community 2 - "Members, Categories & Audit History"
Cohesion: 0.21
Nodes (14): Module: Configuration, Module: Members, Role: Library Assistant (DB: 'Assistant'), Stakeholder: Registered Library Member, BR-04/36: Member Category & Config Validation (snapshot at txn), BR-01/02/03: Registered Member & Unique (IdType, IdNumber) + Email, BR-05/06/07/08: Member Status, Unreturned Block & Audit History, Table: Members (+6 more)

### Community 3 - "Auth, Staff RBAC & Reports"
Cohesion: 0.22
Nodes (13): External: USB Barcode Scanner, Security: JWT + BCrypt + Role Policies, Infra: Web Server (IIS / Nginx, HTTPS 443), Layer: ASP.NET Core Web API (.NET 8, Kestrel), Layer: React SPA (Vite + Router + Axios), Module: Auth & Staff, Module: Reports, Role: Library Manager (DB: 'Manager') (+5 more)

### Community 4 - "Circulation: Loans, Renewals & Returns"
Cohesion: 0.33
Nodes (11): Module: Circulation, BR-12/13/32: Loan Limit, DueDate Calc & Overdue Block (1 Txn), BR-14/15: Renewal Eligibility & Pending Reservation Block, BR-20/21/22: Good->Avail/Reserved; Damaged/Lost->Manager Queue, Table: LoanItems, Table: Loans, Table: RenewalRequests, Table: StaffUsers (+3 more)

### Community 5 - "Architecture, React SPA & Design System"
Cohesion: 0.20
Nodes (10): Cross-Doc Alignment Notes (7 Resolved), Doc: System Architecture PDF, Doc: Figma UI/UX Prototype, Doc: Mini-SRS PDF (v2.0), Token: Gold #A67828 / Cream #F7EEDD / Bg #F4F6F4, Component: 5 Semantic Status Pill Palettes, Token: Brand Green #174A38 / Sage #E4EFE9, Shell: Staff Workspace + Stepper Wizards (+2 more)

### Community 6 - "Background Jobs, Timezone & Email Delivery"
Cohesion: 0.32
Nodes (8): Infra: IClock (Africa/Addis_Ababa, EAT), Job: ReservationExpiryJob (Hourly), Job: OverdueJob (Daily), Layer: Data Access (EF Core 8 + LibraryDbContext), Layer: Application Services (C# + FluentValidation), BR-18/19/35: Collection Window (24h) & Hourly Expiry Job, Integration: MailKit SMTP (Port 587 TLS), US-16: Hold Allocation, Expiry & Collection

### Community 7 - "Module: Resolutions"
Cohesion: 0.50
Nodes (5): Correction 2.4: UX_CopyResolutions_ReplacementCopyId, Module: Resolutions, BR-23: Manager Resolution (Repair, Replace+Archive, Write-off), Table: CopyResolutions, US-14: Damaged & Lost Copy Resolution

## Knowledge Gaps
- **10 isolated node(s):** `Doc: System Architecture PDF`, `Doc: Mini-SRS PDF (v2.0)`, `External: USB Barcode Scanner`, `Role: Public User (Unauthenticated)`, `US-03: Configure Resource Types & Subjects` (+5 more)
  These have ≤1 connection - possible missing edges or undocumented components.