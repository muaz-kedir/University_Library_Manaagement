# Database Relationships & ER Diagram

All **28 foreign key relationships** across the **18 tables** are documented below. Only `ResourceAuthors → Resources` and `Copies → Resources` use `ON DELETE CASCADE`; all other 26 foreign keys use `NO ACTION` (`DeleteBehavior.Restrict`) to preserve historical records (`BR-33`) and avoid multiple cascade paths in SQL Server.

## Entity-Relationship Diagram (All 18 Tables)

```mermaid
erDiagram
    Roles ||--o{ StaffUsers : "RoleId"
    StaffUsers ||--o{ LibrarySettings : "UpdatedBy"
    StaffUsers ||--o{ MemberStatusHistory : "ChangedBy"
    StaffUsers ||--o{ Loans : "CheckedOutBy"
    StaffUsers ||--o{ LoanItems : "ReturnedBy"
    StaffUsers ||--o{ RenewalRequests : "ProcessedBy"
    StaffUsers ||--o{ Reservations : "CreatedBy"
    StaffUsers ||--o{ CopyResolutions : "ResolvedBy"

    ResourceTypes ||--o{ Resources : "ResourceTypeId"
    SubjectCategories ||--o{ Resources : "SubjectCategoryId"
    Resources ||--o{ ResourceAuthors : "ResourceId (CASCADE)"
    Authors ||--o{ ResourceAuthors : "AuthorId"
    Resources ||--o{ Copies : "ResourceId (CASCADE)"
    Resources ||--o{ Reservations : "ResourceId"

    MemberCategories ||--o{ Members : "MemberCategoryId"
    Members ||--o{ MemberStatusHistory : "MemberId"
    Members ||--o{ Loans : "MemberId"
    Members ||--o{ Reservations : "MemberId"
    Members ||--o{ EmailNotifications : "MemberId"

    Loans ||--|{ LoanItems : "LoanId"
    Copies ||--o{ LoanItems : "CopyId"
    LoanItems ||--o{ RenewalRequests : "LoanItemId"
    Copies ||--o{ Reservations : "AllocatedCopyId"
    LoanItems ||--o| Reservations : "LoanItemId (UX 1:0..1)"
    Copies ||--o{ CopyResolutions : "CopyId"
    Copies ||--o| CopyResolutions : "ReplacementCopyId (UX 1:0..1)"
    LoanItems ||--o{ EmailNotifications : "LoanItemId (XOR)"
    Reservations ||--o{ EmailNotifications : "ReservationId (XOR)"

    Roles {
        int RoleId PK
        nvarchar RoleName UK
    }
    StaffUsers {
        int StaffId PK
        nvarchar Username UK
        int RoleId FK
        nvarchar AccountStatus
    }
    LibrarySettings {
        int SettingId PK "CHECK = 1"
        int CollectionPeriodHours "CHECK >= 1"
        int UpdatedBy FK "nullable"
    }
    ResourceTypes {
        int ResourceTypeId PK
        nvarchar TypeName UK
        bit IsActive
    }
    SubjectCategories {
        int SubjectCategoryId PK
        nvarchar SubjectName UK
        bit IsActive
    }
    Authors {
        int AuthorId PK
        nvarchar FullName
    }
    Resources {
        int ResourceId PK
        int ResourceTypeId FK
        int SubjectCategoryId FK
        nvarchar Title
        nvarchar Status
        timestamptz ArchivedAt "nullable"
    }
    ResourceAuthors {
        int ResourceAuthorId PK
        int ResourceId FK "UK w/ AuthorId, Order"
        int AuthorId FK
        tinyint AuthorOrder
    }
    Copies {
        int CopyId PK
        int ResourceId FK
        nvarchar Barcode "UX filtered"
        nvarchar Status
    }
    MemberCategories {
        int MemberCategoryId PK
        nvarchar CategoryName UK
        nvarchar IdType
        int MaxLoans
        int LoanDurationDays
        int MaxRenewals
        bit RenewalAllowed
    }
    Members {
        int MemberId PK
        nvarchar IdType "UX w/ IdNumber"
        nvarchar IdNumber "UX w/ IdType"
        int MemberCategoryId FK
        nvarchar Email
        nvarchar Phone
        nvarchar Status
    }
    MemberStatusHistory {
        int HistoryId PK
        int MemberId FK
        nvarchar OldStatus
        nvarchar NewStatus
        int ChangedBy FK
    }
    Loans {
        int LoanId PK
        int MemberId FK
        int CheckedOutBy FK
        timestamptz CheckoutAt
    }
    LoanItems {
        int LoanItemId PK
        int LoanId FK
        int CopyId FK "UX open"
        date DueDate
        int RenewalCount
        nvarchar Status
        int OverdueDays "nullable"
        nvarchar ReturnCondition "nullable"
        int ReturnedBy FK "nullable"
    }
    RenewalRequests {
        int RenewalId PK
        int LoanItemId FK
        nvarchar Decision
        date OldDueDate
        date NewDueDate "nullable"
        int ProcessedBy FK
    }
    Reservations {
        int ReservationId PK
        int ResourceId FK
        int MemberId FK
        int CreatedBy FK
        nvarchar Status
        int AllocatedCopyId FK "UX Allocated"
        int LoanItemId FK "UX not null"
        timestamptz CollectionDeadline "nullable"
        timestamptz ClosedAt "nullable"
    }
    CopyResolutions {
        int ResolutionId PK
        int CopyId FK
        nvarchar CopyStatusBefore
        nvarchar Decision
        int ReplacementCopyId FK "UX not null"
        int ResolvedBy FK
    }
    EmailNotifications {
        int EmailId PK
        int MemberId FK
        nvarchar Type
        int LoanItemId FK "XOR"
        int ReservationId FK "XOR"
        date ReminderDate "nullable"
        nvarchar Status
        int AttemptCount "0..3"
        timestamptz SentAt "nullable"
    }
```

## Foreign Key Catalog (28 Total)

| FK Name | Child Table (Column) | Parent Table (Column) | Delete Action | Cardinality |
|---|---|---|---|---|
| `FK_StaffUsers_Roles` | `StaffUsers.RoleId` | `Roles.RoleId` | `NO ACTION` | `1:N` |
| `FK_LibrarySettings_StaffUsers` | `LibrarySettings.UpdatedBy` | `StaffUsers.StaffId` | `NO ACTION` | `1:N` (opt) |
| `FK_Resources_ResourceTypes` | `Resources.ResourceTypeId` | `ResourceTypes.ResourceTypeId` | `NO ACTION` | `1:N` |
| `FK_Resources_SubjectCategories` | `Resources.SubjectCategoryId` | `SubjectCategories.SubjectCategoryId` | `NO ACTION` | `1:N` |
| `FK_ResourceAuthors_Resources` | `ResourceAuthors.ResourceId` | `Resources.ResourceId` | **`CASCADE`** | `1:N` |
| `FK_ResourceAuthors_Authors` | `ResourceAuthors.AuthorId` | `Authors.AuthorId` | `NO ACTION` | `1:N` |
| `FK_Copies_Resources` | `Copies.ResourceId` | `Resources.ResourceId` | **`CASCADE`** | `1:N` |
| `FK_Members_MemberCategories` | `Members.MemberCategoryId` | `MemberCategories.MemberCategoryId` | `NO ACTION` | `1:N` |
| `FK_MemberStatusHistory_Members` | `MemberStatusHistory.MemberId` | `Members.MemberId` | `NO ACTION` | `1:N` |
| `FK_MemberStatusHistory_StaffUsers` | `MemberStatusHistory.ChangedBy` | `StaffUsers.StaffId` | `NO ACTION` | `1:N` |
| `FK_Loans_Members` | `Loans.MemberId` | `Members.MemberId` | `NO ACTION` | `1:N` |
| `FK_Loans_StaffUsers` | `Loans.CheckedOutBy` | `StaffUsers.StaffId` | `NO ACTION` | `1:N` |
| `FK_LoanItems_Loans` | `LoanItems.LoanId` | `Loans.LoanId` | `NO ACTION` | `1:N` |
| `FK_LoanItems_Copies` | `LoanItems.CopyId` | `Copies.CopyId` | `NO ACTION` | `1:N` |
| `FK_LoanItems_StaffUsers` | `LoanItems.ReturnedBy` | `StaffUsers.StaffId` | `NO ACTION` | `1:N` (opt) |
| `FK_RenewalRequests_LoanItems` | `RenewalRequests.LoanItemId` | `LoanItems.LoanItemId` | `NO ACTION` | `1:N` |
| `FK_RenewalRequests_StaffUsers` | `RenewalRequests.ProcessedBy` | `StaffUsers.StaffId` | `NO ACTION` | `1:N` |
| `FK_Reservations_Resources` | `Reservations.ResourceId` | `Resources.ResourceId` | `NO ACTION` | `1:N` |
| `FK_Reservations_Members` | `Reservations.MemberId` | `Members.MemberId` | `NO ACTION` | `1:N` |
| `FK_Reservations_StaffUsers` | `Reservations.CreatedBy` | `StaffUsers.StaffId` | `NO ACTION` | `1:N` |
| `FK_Reservations_Copies` | `Reservations.AllocatedCopyId` | `Copies.CopyId` | `NO ACTION` | `1:N` (opt) |
| `FK_Reservations_LoanItems` | `Reservations.LoanItemId` | `LoanItems.LoanItemId` | `NO ACTION` | `1:0..1` |
| `FK_CopyResolutions_Copies` | `CopyResolutions.CopyId` | `Copies.CopyId` | `NO ACTION` | `1:N` |
| `FK_CopyResolutions_ReplacementCopies` | `CopyResolutions.ReplacementCopyId` | `Copies.CopyId` | `NO ACTION` | `1:0..1` |
| `FK_CopyResolutions_StaffUsers` | `CopyResolutions.ResolvedBy` | `StaffUsers.StaffId` | `NO ACTION` | `1:N` |
| `FK_EmailNotifications_Members` | `EmailNotifications.MemberId` | `Members.MemberId` | `NO ACTION` | `1:N` |
| `FK_EmailNotifications_LoanItems` | `EmailNotifications.LoanItemId` | `LoanItems.LoanItemId` | `NO ACTION` | `1:N` (opt, XOR) |
| `FK_EmailNotifications_Reservations` | `EmailNotifications.ReservationId` | `Reservations.ReservationId` | `NO ACTION` | `1:N` (opt, XOR) |
