# Database Seed Data Specification

Seeding is implemented in `Library.Api/Data/Seed/DatabaseSeeder.cs` and is **100% idempotent**: running it multiple times never creates duplicate records or overwrites existing customized values.

## 1. Roles (`public.Roles`)

| `RoleName` | Notes |
|---|---|
| `Manager` | Full administrative, reporting, resolution, and staff-management permissions |
| `Assistant` | Daily catalog, member, circulation, reservation, and overdue operations |

## 2. Resource Types (`public.ResourceTypes`)

| `TypeName` | `IsActive` |
|---|---|
| `Book` | `1` |
| `Journal` | `1` |
| `Thesis` | `1` |
| `Reference` | `1` |

## 3. Subject Categories (`public.SubjectCategories`)

| `SubjectName` | `IsActive` |
|---|---|
| `Agriculture` | `1` |
| `Computer Science` | `1` |
| `Economics` | `1` |
| `Environmental Studies` | `1` |
| `Engineering` | `1` |
| `Health Sciences` | `1` |
| `Natural Sciences` | `1` |
| `Social Sciences` | `1` |

## 4. Member Categories (`public.MemberCategories`)

All six approved baseline categories from the Mini-SRS and Logical Schema:

| `CategoryName` | `IdType` | `MaxLoans` | `LoanDurationDays` | `MaxRenewals` | `RenewalAllowed` |
|---|---|---:|---:|---:|---|
| `Students` | `University` | `4` | `14` | `1` | `1` (`true`) |
| `Academic Staff` | `University` | `8` | `30` | `2` | `1` (`true`) |
| `Administrative Staff` | `University` | `4` | `21` | `1` | `1` (`true`) |
| `Researchers` | `National` | `6` | `30` | `2` | `1` (`true`) |
| `Visiting Scholars` | `National` | `5` | `21` | `1` | `1` (`true`) |
| `External Members` | `National` | `2` | `14` | `0` | `0` (`false`) |

*(All values satisfy `MaxLoans >= 1`, `LoanDurationDays >= 1`, `MaxRenewals >= 0`.)*

## 5. Library Settings (`public.LibrarySettings`)

| `SettingId` | `CollectionPeriodHours` | `UpdatedBy` |
|---:|---:|---|
| `1` | `24` | `NULL` |

## 6. Initial Manager Account (Controlled Bootstrap — No Hardcoded Password)

No default password or hardcoded staff account is inserted by default.

An initial active `Manager` account is created **only when all four** configuration keys are provided via `dotnet user-secrets` or environment variables **and** no active Manager exists yet:

- `BootstrapManager:FullName`
- `BootstrapManager:Username`
- `BootstrapManager:Email`
- `BootstrapManager:Password` (hashed immediately with **BCrypt** before saving to `StaffUsers.PasswordHash`)
