# Database Constraints and Indexes

## 1. Unique Constraints & Unique Indexes

| Index Name | Table | Columns | Filter | Source / Rule |
|---|---|---|---|---|
| `UQ_Roles_RoleName` | `Roles` | `(RoleName)` | — | Unique role names |
| `UQ_StaffUsers_Username` | `StaffUsers` | `(Username)` | — | `BR-26` |
| `UQ_ResourceTypes_TypeName` | `ResourceTypes` | `(TypeName)` | — | `BR-36` |
| `UQ_SubjectCategories_SubjectName` | `SubjectCategories` | `(SubjectName)` | — | `BR-36` |
| `UQ_ResourceAuthors_Resource_Author` | `ResourceAuthors` | `(ResourceId, AuthorId)` | — | No duplicate author per resource |
| `UX_ResourceAuthors_Resource_AuthorOrder` | `ResourceAuthors` | `(ResourceId, AuthorOrder)` | — | **Addendum 2.2** |
| `UX_Copies_Barcode` | `Copies` | `(Barcode)` | `WHERE "Barcode" IS NOT NULL` | `BR-10` |
| `UQ_MemberCategories_CategoryName` | `MemberCategories` | `(CategoryName)` | — | `BR-36` |
| `UX_Members_IdType_IdNumber` | `Members` | `(IdType, IdNumber)` | — | **Addendum 2.1** (`BR-02`, `BR-03`) |
| `UX_LoanItems_OpenCopyId` | `LoanItems` | `(CopyId)` | `WHERE "Status" <> 'Closed'` | `BR-11` |
| `UX_Reservations_ActiveMemberResource` | `Reservations` | `(ResourceId, MemberId)` | `WHERE "Status" IN ('Waiting', 'Allocated')` | `BR-16` |
| `UX_Reservations_LoanItemId` | `Reservations` | `(LoanItemId)` | `WHERE "LoanItemId" IS NOT NULL` | **Addendum 2.3** (`1:0..1`) |
| `UX_Reservations_AllocatedCopyId` | `Reservations` | `(AllocatedCopyId)` | `WHERE "Status" = 'Allocated' AND "AllocatedCopyId" IS NOT NULL` | **Addendum 2.3** (exclusive hold) |
| `UX_CopyResolutions_ReplacementCopyId` | `CopyResolutions` | `(ReplacementCopyId)` | `WHERE "ReplacementCopyId" IS NOT NULL` | **Addendum 2.4** (`1:0..1`) |
| `UX_EmailNotifications_OverdueReminderDate` | `EmailNotifications` | `(LoanItemId, ReminderDate)` | `WHERE "Type" = 'OverdueReminder' AND "ReminderDate" IS NOT NULL` | **Addendum 2.5** (idempotency) |
| `UX_EmailNotifications_HoldType` | `EmailNotifications` | `(ReservationId, "Type")` | `WHERE "Type" IN ('HoldAvailable', 'HoldExpired')` | **Addendum 2.5** (idempotency) |

## 2. CHECK Constraints

| Table | Constraint Name | Expression |
|---|---|---|
| `Roles` | `CK_Roles_RoleName` | `"RoleName" IN ('Manager', 'Assistant')` |
| `StaffUsers` | `CK_StaffUsers_AccountStatus` | `"AccountStatus" IN ('Active', 'Inactive')` |
| `LibrarySettings` | `CK_LibrarySettings_SettingId` | `"SettingId" = 1` |
| `LibrarySettings` | `CK_LibrarySettings_CollectionPeriodHours` | `"CollectionPeriodHours" >= 1` |
| `Resources` | `CK_Resources_PublicationYear` | `"PublicationYear" BETWEEN 1000 AND 9999` |
| `Resources` | `CK_Resources_Status` | `"Status" IN ('Active', 'Archived')` |
| `Resources` | `CK_Resources_ArchivedAt` | `"Status" <> 'Archived' OR "ArchivedAt" IS NOT NULL` |
| `Copies` | `CK_Copies_Status` | `"Status" IN ('Available', 'Borrowed', 'Reserved', 'Damaged', 'Lost', 'Archived')` |
| `MemberCategories` | `CK_MemberCategories_IdType` | `"IdType" IN ('University', 'National')` |
| `MemberCategories` | `CK_MemberCategories_MaxLoans` | `"MaxLoans" >= 1` |
| `MemberCategories` | `CK_MemberCategories_LoanDurationDays` | `"LoanDurationDays" >= 1` |
| `MemberCategories` | `CK_MemberCategories_MaxRenewals` | `"MaxRenewals" >= 0` |
| `Members` | `CK_Members_IdType` | `"IdType" IN ('University', 'National')` |
| `Members` | `CK_Members_Status` | `"Status" IN ('Active', 'Suspended', 'Inactive')` |
| `MemberStatusHistory` | `CK_MemberStatusHistory_OldStatus` | `"OldStatus" IN ('Active', 'Suspended', 'Inactive')` |
| `MemberStatusHistory` | `CK_MemberStatusHistory_NewStatus` | `"NewStatus" IN ('Active', 'Suspended', 'Inactive')` |
| `MemberStatusHistory` | `CK_MemberStatusHistory_Changed` | `"NewStatus" <> "OldStatus"` |
| `LoanItems` | `CK_LoanItems_RenewalCount` | `"RenewalCount" >= 0` |
| `LoanItems` | `CK_LoanItems_Status` | `"Status" IN ('Active', 'Overdue', 'Closed')` |
| `LoanItems` | `CK_LoanItems_OverdueDays` | `"OverdueDays" IS NULL OR "OverdueDays" >= 0` |
| `LoanItems` | `CK_LoanItems_ReturnCondition` | `"ReturnCondition" IS NULL OR "ReturnCondition" IN ('Good', 'Damaged', 'Lost/Missing')` |
| `LoanItems` | `CK_LoanItems_ClosedConsistency` | `Closed` ⇒ `ReturnedAt`, `ReturnCondition`, `OverdueDays` all NOT NULL; otherwise all NULL |
| `LoanItems` | `CK_LoanItems_ReturnNote` | `"ReturnCondition" IS NULL OR "ReturnCondition" = 'Good' OR "ReturnNote" IS NOT NULL` |
| `RenewalRequests` | `CK_RenewalRequests_Decision` | `"Decision" IN ('Approved', 'Rejected')` |
| `RenewalRequests` | `CK_RenewalRequests_RejectionReason` | `"Decision" <> 'Rejected' OR "RejectionReason" IS NOT NULL` |
| `RenewalRequests` | `CK_RenewalRequests_NewDueDate` | `"Decision" <> 'Approved' OR "NewDueDate" IS NOT NULL` |
| `Reservations` | `CK_Reservations_Status` | `"Status" IN ('Waiting', 'Allocated', 'Collected', 'Expired', 'Cancelled')` |
| `Reservations` | `CK_Reservations_DeadlineAfterAlloc` | `"CollectionDeadline" IS NULL OR ("AllocatedAt" IS NOT NULL AND "CollectionDeadline" > "AllocatedAt")` |
| `Reservations` | `CK_Reservations_StatusConsistency` | Enforces exact status-dependent nullability for `Waiting`, `Allocated`, `Collected`, `Expired`, and `Cancelled` |
| `CopyResolutions` | `CK_CopyResolutions_CopyStatusBefore` | `"CopyStatusBefore" IN ('Damaged', 'Lost')` |
| `CopyResolutions` | `CK_CopyResolutions_Decision` | `"Decision" IN ('Repair', 'Replace', 'Write-off')` |
| `CopyResolutions` | `CK_CopyResolutions_RepairOnlyDamaged` | `"Decision" <> 'Repair' OR "CopyStatusBefore" = 'Damaged'` |
| `CopyResolutions` | `CK_CopyResolutions_ReplaceOnlyLost` | `"Decision" <> 'Replace' OR "CopyStatusBefore" = 'Lost'` |
| `CopyResolutions` | `CK_CopyResolutions_ReplacementCopy` | `("Decision" = 'Replace' AND "ReplacementCopyId" IS NOT NULL) OR ("Decision" <> 'Replace' AND "ReplacementCopyId" IS NULL)` |
| `EmailNotifications` | `CK_EmailNotifications_Type` | `"Type" IN ('OverdueReminder', 'HoldAvailable', 'HoldExpired')` |
| `EmailNotifications` | `CK_EmailNotifications_Status` | `"Status" IN ('Pending', 'Sent', 'Failed')` |
| `EmailNotifications` | `CK_EmailNotifications_AttemptCount` | `"AttemptCount" BETWEEN 0 AND 3` |
| `EmailNotifications` | `CK_EmailNotifications_Target` | `OverdueReminder` ⇒ `LoanItemId NOT NULL, ReservationId NULL`; hold emails ⇒ `ReservationId NOT NULL, LoanItemId NULL` |
| `EmailNotifications` | `CK_EmailNotifications_ReminderDate` | `OverdueReminder` ⇒ `ReminderDate NOT NULL`; hold emails ⇒ `ReminderDate NULL` |
| `EmailNotifications` | `CK_EmailNotifications_SentAt` | `Sent` ⇒ `SentAt NOT NULL`; otherwise `SentAt IS NULL` |
