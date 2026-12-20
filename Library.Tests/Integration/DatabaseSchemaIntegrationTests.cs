using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Xunit;

namespace Library.Tests.Integration;

[Collection("PostgreSqlDatabase")]
public class DatabaseSchemaIntegrationTests
{
    private readonly PostgreSqlTestFixture _fixture;

    private static readonly string[] ExpectedTables =
    [
        "Authors",
        "Copies",
        "CopyResolutions",
        "EmailNotifications",
        "LibrarySettings",
        "LoanItems",
        "Loans",
        "MemberCategories",
        "Members",
        "MemberStatusHistory",
        "RenewalRequests",
        "Reservations",
        "ResourceAuthors",
        "Resources",
        "ResourceTypes",
        "Roles",
        "StaffUsers",
        "SubjectCategories"
    ];

    public DatabaseSchemaIntegrationTests(PostgreSqlTestFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record SeedGraph(
        int ManagerRoleId,
        int AssistantRoleId,
        int StaffId,
        int ResourceTypeId,
        int SubjectCategoryId,
        int UniversityCategoryId,
        int NationalCategoryId);

    private async Task<SeedGraph> CreateBaselineGraphAsync(LibraryDbContext db, string tag)
    {
        var managerRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleName == "Manager");
        if (managerRole is null)
        {
            managerRole = new Role { RoleName = "Manager" };
            db.Roles.Add(managerRole);
            await db.SaveChangesAsync();
        }

        var assistantRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleName == "Assistant");
        if (assistantRole is null)
        {
            assistantRole = new Role { RoleName = "Assistant" };
            db.Roles.Add(assistantRole);
            await db.SaveChangesAsync();
        }

        var staff = new StaffUser
        {
            FullName = $"Test Staff {tag}",
            Username = $"staff_{tag}",
            Email = $"staff_{tag}@haramaya.edu.et",
            PasswordHash = "$2a$11$placeholderhashvalueforintegrationtestonly0000000000000",
            RoleId = managerRole.RoleId,
            AccountStatus = DomainConstants.AccountStatuses.Active
        };
        db.StaffUsers.Add(staff);

        var rt = new ResourceType { TypeName = $"Type_{tag}", IsActive = true };
        var sc = new SubjectCategory { SubjectName = $"Subject_{tag}", IsActive = true };
        var uniCat = new MemberCategory
        {
            CategoryName = $"UniCat_{tag}",
            IdType = DomainConstants.IdTypes.University,
            MaxLoans = 4,
            LoanDurationDays = 14,
            MaxRenewals = 1,
            RenewalAllowed = true
        };
        var natCat = new MemberCategory
        {
            CategoryName = $"NatCat_{tag}",
            IdType = DomainConstants.IdTypes.National,
            MaxLoans = 2,
            LoanDurationDays = 14,
            MaxRenewals = 0,
            RenewalAllowed = false
        };

        db.ResourceTypes.Add(rt);
        db.SubjectCategories.Add(sc);
        db.MemberCategories.AddRange(uniCat, natCat);
        await db.SaveChangesAsync();

        return new SeedGraph(
            managerRole.RoleId,
            assistantRole.RoleId,
            staff.StaffId,
            rt.ResourceTypeId,
            sc.SubjectCategoryId,
            uniCat.MemberCategoryId,
            natCat.MemberCategoryId);
    }

    private async Task<(Resource Resource, Copy Copy1, Copy Copy2, Member Member1, Member Member2)> CreateSampleEntitiesAsync(
        LibraryDbContext db, SeedGraph g, string tag)
    {
        var resource = new Resource
        {
            Title = $"Soil Science {tag}",
            ResourceTypeId = g.ResourceTypeId,
            SubjectCategoryId = g.SubjectCategoryId,
            PublicationYear = 2024,
            Status = DomainConstants.ResourceStatuses.Active
        };
        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        var c1 = new Copy { ResourceId = resource.ResourceId, Barcode = $"BC-{tag}-1" };
        var c2 = new Copy { ResourceId = resource.ResourceId, Barcode = $"BC-{tag}-2" };
        var m1 = new Member
        {
            IdType = DomainConstants.IdTypes.University,
            IdNumber = $"HU-{tag}-1",
            FullName = "Member One",
            MemberCategoryId = g.UniversityCategoryId,
            Email = $"m1_{tag}@example.org",
            Phone = "+251911000001"
        };
        var m2 = new Member
        {
            IdType = DomainConstants.IdTypes.National,
            IdNumber = $"NAT-{tag}-2",
            FullName = "Member Two",
            MemberCategoryId = g.NationalCategoryId,
            Email = $"m2_{tag}@example.org",
            Phone = "+251922222222"
        };
        db.Copies.AddRange(c1, c2);
        db.Members.AddRange(m1, m2);
        await db.SaveChangesAsync();

        return (resource, c1, c2, m1, m2);
    }

    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    private async Task<long> ExecuteScalarLongAsync(string sql)
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task<List<string>> QueryStringsAsync(string sql)
    {
        var list = new List<string>();
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(reader.GetString(0));
        }
        return list;
    }

    private async Task<PostgresException> AssertPgFailsAsync(string sql)
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
    }

    // 1. Database connection & EF Core provider check
    [Fact]
    public async Task DatabaseConnectionUsesPostgreSqlExclusively()
    {
        await using var db = _fixture.CreateDbContext();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", db.Database.ProviderName);
        Assert.True(await db.Database.CanConnectAsync());
    }

    // 2 & 3. All 18 tables exist in public schema
    [Fact]
    public async Task All18ApprovedTablesExistInPublicSchema()
    {
        var tables = await QueryStringsAsync("""
            SELECT table_name
            FROM information_schema.tables
            WHERE table_schema = 'public'
              AND table_type = 'BASE TABLE'
              AND table_name <> '__EFMigrationsHistory'
            ORDER BY table_name;
            """);

        Assert.Equal(18, tables.Count);
        Assert.Equal(ExpectedTables.OrderBy(t => t, StringComparer.Ordinal), tables.OrderBy(t => t, StringComparer.Ordinal));
    }

    // 4 & 5. Primary keys, foreign keys, and safe delete behaviors
    [Fact]
    public async Task PrimaryKeysForeignKeysAndDeleteBehaviorsAreCorrect()
    {
        var pkCount = await ExecuteScalarLongAsync("""
            SELECT COUNT(*)
            FROM pg_constraint c
            JOIN pg_class t ON c.conrelid = t.oid
            JOIN pg_namespace n ON t.relnamespace = n.oid
            WHERE c.contype = 'p' AND n.nspname = 'public' AND t.relname <> '__EFMigrationsHistory';
            """);
        Assert.Equal(18, pkCount);

        var cascadingFks = await QueryStringsAsync("""
            SELECT conname
            FROM pg_constraint c
            JOIN pg_namespace n ON c.connamespace = n.oid
            WHERE c.contype = 'f' AND n.nspname = 'public' AND c.confdeltype = 'c'
            ORDER BY conname;
            """);
        Assert.Equal(new[] { "FK_Copies_Resources", "FK_ResourceAuthors_Resources" }, cascadingFks);

        var totalFks = await ExecuteScalarLongAsync("""
            SELECT COUNT(*)
            FROM pg_constraint c
            JOIN pg_namespace n ON c.connamespace = n.oid
            WHERE c.contype = 'f' AND n.nspname = 'public';
            """);
        Assert.Equal(28, totalFks);

        var partialUniqueIdxCount = await ExecuteScalarLongAsync("""
            SELECT COUNT(*)
            FROM pg_indexes
            WHERE schemaname = 'public'
              AND indexdef LIKE '%CREATE UNIQUE INDEX%'
              AND indexdef LIKE '%WHERE%';
            """);
        Assert.Equal(8, partialUniqueIdxCount);
    }

    // 6. Required & nullable columns
    [Fact]
    public async Task RequiredFieldsRejectNullValuesAndOptionalFieldsAcceptNull()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Members" ("IdType", "IdNumber", "FullName", "MemberCategoryId", "Email", "Phone", "Status")
            VALUES ('University', 'NULL-{tag}', 'No Email', {g.UniversityCategoryId}, NULL, '+251900000000', 'Active');
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Members" ("IdType", "IdNumber", "FullName", "MemberCategoryId", "Email", "Phone", "Status")
            VALUES ('University', 'NULL2-{tag}', 'No Phone', {g.UniversityCategoryId}, 'a@b.c', NULL, 'Active');
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Members" ("IdType", "IdNumber", "FullName", "MemberCategoryId", "Email", "Phone", "Status")
            VALUES (NULL, 'NULL3-{tag}', 'No Type', {g.UniversityCategoryId}, 'a@b.c', '+251900000000', 'Active');
            """);

        // Optional columns accept NULL
        var res = new Resource
        {
            Title = $"Optional Fields {tag}",
            ResourceTypeId = g.ResourceTypeId,
            SubjectCategoryId = g.SubjectCategoryId,
            PublicationYear = 2024,
            Publisher = null,
            IsbnIssn = null,
            ShelfLocation = null,
            CoverImagePath = null
        };
        db.Resources.Add(res);
        await db.SaveChangesAsync();
        db.Copies.Add(new Copy { ResourceId = res.ResourceId, Barcode = null, Notes = null });
        await db.SaveChangesAsync();
    }

    // 7. Default values (UTC timestamptz, statuses, flags)
    [Fact]
    public async Task DatabaseDefaultValuesWorkCorrectlyInPostgreSql()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);

        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"""
            INSERT INTO public."Resources" ("Title", "ResourceTypeId", "SubjectCategoryId", "PublicationYear")
            VALUES ('Defaults {tag}', {g.ResourceTypeId}, {g.SubjectCategoryId}, 2025)
            RETURNING "Status", "CreatedAt", "UpdatedAt";
            """;
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        Assert.Equal("Active", r.GetString(0));
        Assert.True((DateTime.UtcNow - r.GetDateTime(1).ToUniversalTime()).TotalMinutes < 5);
        Assert.True((DateTime.UtcNow - r.GetDateTime(2).ToUniversalTime()).TotalMinutes < 5);
    }

    // 8. Unique constraints & ResourceAuthors ordering
    [Fact]
    public async Task UniqueConstraintsAndAuthorOrderRejectDuplicates()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);

        await AssertPgFailsAsync($"""
            INSERT INTO public."StaffUsers" ("FullName", "Username", "Email", "PasswordHash", "RoleId", "AccountStatus")
            VALUES ('Dup', 'staff_{tag}', 'dup@haramaya.edu.et', 'hash', {g.ManagerRoleId}, 'Active');
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."ResourceTypes" ("TypeName", "IsActive") VALUES ('Type_{tag}', true);
            """);

        var res = new Resource
        {
            Title = $"Multi Author {tag}",
            ResourceTypeId = g.ResourceTypeId,
            SubjectCategoryId = g.SubjectCategoryId,
            PublicationYear = 2025
        };
        var a1 = new Author { FullName = "Author One" };
        var a2 = new Author { FullName = "Author Two" };
        db.Resources.Add(res);
        db.Authors.AddRange(a1, a2);
        await db.SaveChangesAsync();

        db.ResourceAuthors.Add(new ResourceAuthor { ResourceId = res.ResourceId, AuthorId = a1.AuthorId, AuthorOrder = 1 });
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."ResourceAuthors" ("ResourceId", "AuthorId", "AuthorOrder")
            VALUES ({res.ResourceId}, {a1.AuthorId}, 2);
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."ResourceAuthors" ("ResourceId", "AuthorId", "AuthorOrder")
            VALUES ({res.ResourceId}, {a2.AuthorId}, 1);
            """);

        // AuthorOrder range CHECK preserves TINYINT 0..255 domain
        await AssertPgFailsAsync($"""
            INSERT INTO public."ResourceAuthors" ("ResourceId", "AuthorId", "AuthorOrder")
            VALUES ({res.ResourceId}, {a2.AuthorId}, 300);
            """);
    }

    // 9. Composite member identity uniqueness (Addendum 2.1)
    [Fact]
    public async Task CompositeMemberIdentityUniquenessAllowsSameNumberAcrossTypes()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);
        var sharedNumber = $"SAME-{tag}";

        db.Members.AddRange(
            new Member
            {
                IdType = DomainConstants.IdTypes.University,
                IdNumber = sharedNumber,
                FullName = "Uni Person",
                MemberCategoryId = g.UniversityCategoryId,
                Email = $"u_{tag}@example.org",
                Phone = "+251911111111"
            },
            new Member
            {
                IdType = DomainConstants.IdTypes.National,
                IdNumber = sharedNumber,
                FullName = "Nat Person",
                MemberCategoryId = g.NationalCategoryId,
                Email = $"n_{tag}@example.org",
                Phone = "+251922222222"
            });
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."Members" ("IdType", "IdNumber", "FullName", "MemberCategoryId", "Email", "Phone")
            VALUES ('University', '{sharedNumber}', 'Dup Uni', {g.UniversityCategoryId}, 'd@example.org', '+251933333333');
            """);
    }

    // 10. Optional barcode partial unique index
    [Fact]
    public async Task PartialBarcodeIndexAllowsMultipleNullsAndRejectsDuplicateNonNull()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);
        var res = new Resource
        {
            Title = $"Barcode Test {tag}",
            ResourceTypeId = g.ResourceTypeId,
            SubjectCategoryId = g.SubjectCategoryId,
            PublicationYear = 2023
        };
        db.Resources.Add(res);
        await db.SaveChangesAsync();

        db.Copies.AddRange(
            new Copy { ResourceId = res.ResourceId, Barcode = null },
            new Copy { ResourceId = res.ResourceId, Barcode = null },
            new Copy { ResourceId = res.ResourceId, Barcode = $"UNQ-{tag}" });
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."Copies" ("ResourceId", "Barcode", "Status")
            VALUES ({res.ResourceId}, 'UNQ-{tag}', 'Available');
            """);
    }

    // 11. Transaction rollback preserves consistency
    [Fact]
    public async Task TransactionRollbackLeavesNoPartialLoanOrCopyChange()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);
        var (_, c1, _, m1, _) = await CreateSampleEntitiesAsync(db, g, tag);

        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var loan = new Loan { MemberId = m1.MemberId, CheckedOutBy = g.StaffId };
            db.Loans.Add(loan);
            await db.SaveChangesAsync();

            db.LoanItems.Add(new LoanItem { LoanId = loan.LoanId, CopyId = c1.CopyId, DueDate = new DateOnly(2027, 4, 1) });
            c1.Status = DomainConstants.CopyStatuses.Borrowed;
            await db.SaveChangesAsync();

            await tx.RollbackAsync();
        }

        await using var verifyDb = _fixture.CreateDbContext();
        Assert.Equal(0, await verifyDb.LoanItems.CountAsync(li => li.CopyId == c1.CopyId));
        var reloadedCopy = await verifyDb.Copies.FindAsync(c1.CopyId);
        Assert.Equal(DomainConstants.CopyStatuses.Available, reloadedCopy!.Status);
    }

    // 12. Concurrent borrowing protection (UX_LoanItems_OpenCopyId)
    [Fact]
    public async Task ConcurrentBorrowingAllowsExactlyOneOpenLoanPerCopy()
    {
        await using var setupDb = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(setupDb, tag);
        var (_, c1, _, m1, m2) = await CreateSampleEntitiesAsync(setupDb, g, tag);

        var barrier = new SemaphoreSlim(0, 2);
        async Task<bool> TryBorrowAsync(int memberId)
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var loan = new Loan { MemberId = memberId, CheckedOutBy = g.StaffId };
            db.Loans.Add(loan);
            await db.SaveChangesAsync();

            barrier.Release();
            await Task.Delay(50);

            db.LoanItems.Add(new LoanItem
            {
                LoanId = loan.LoanId,
                CopyId = c1.CopyId,
                DueDate = new DateOnly(2027, 4, 15),
                Status = DomainConstants.LoanItemStatuses.Active
            });
            try
            {
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await tx.RollbackAsync();
                return false;
            }
        }

        var results = await Task.WhenAll(TryBorrowAsync(m1.MemberId), TryBorrowAsync(m2.MemberId));
        Assert.Equal(1, results.Count(r => r));
        Assert.Equal(1, results.Count(r => !r));

        await using var checkDb = _fixture.CreateDbContext();
        Assert.Equal(1, await checkDb.LoanItems.CountAsync(li => li.CopyId == c1.CopyId && li.Status != "Closed"));
    }

    // 13. Concurrent reservation allocation protection (SELECT ... FOR UPDATE + partial unique index)
    [Fact]
    public async Task ConcurrentReservationAllocationAllowsExactlyOneHolderPerCopy()
    {
        await using var setupDb = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(setupDb, tag);
        var (res, c1, _, m1, m2) = await CreateSampleEntitiesAsync(setupDb, g, tag);

        var r1 = new Reservation { ResourceId = res.ResourceId, MemberId = m1.MemberId, CreatedBy = g.StaffId };
        var r2 = new Reservation { ResourceId = res.ResourceId, MemberId = m2.MemberId, CreatedBy = g.StaffId };
        setupDb.Reservations.AddRange(r1, r2);
        await setupDb.SaveChangesAsync();

        var allocAt = new DateTime(2027, 5, 1, 10, 0, 0, DateTimeKind.Utc);
        async Task<bool> TryAllocateAsync(int reservationId)
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            // PostgreSQL row lock on copy before allocation
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {c1.CopyId} FOR UPDATE
                """);

            var alreadyAllocated = await db.Reservations
                .AnyAsync(r => r.AllocatedCopyId == c1.CopyId && r.Status == DomainConstants.ReservationStatuses.Allocated);
            if (alreadyAllocated)
            {
                await tx.RollbackAsync();
                return false;
            }

            var target = await db.Reservations.SingleAsync(r => r.ReservationId == reservationId);
            target.Status = DomainConstants.ReservationStatuses.Allocated;
            target.AllocatedCopyId = c1.CopyId;
            target.AllocatedAt = allocAt;
            target.CollectionDeadline = allocAt.AddHours(24);
            try
            {
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await tx.RollbackAsync();
                return false;
            }
        }

        var results = await Task.WhenAll(TryAllocateAsync(r1.ReservationId), TryAllocateAsync(r2.ReservationId));
        Assert.Equal(1, results.Count(r => r));
        Assert.Equal(1, results.Count(r => !r));
    }

    // 14. Reservation checks, status consistency & history preservation
    [Fact]
    public async Task ReservationConstraintsAndHistoryPreservationAreEnforced()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);
        var (res, c1, c2, m1, m2) = await CreateSampleEntitiesAsync(db, g, tag);

        var allocAt = new DateTime(2027, 3, 1, 10, 0, 0, DateTimeKind.Utc);
        var r1 = new Reservation
        {
            ResourceId = res.ResourceId,
            MemberId = m1.MemberId,
            CreatedBy = g.StaffId,
            Status = DomainConstants.ReservationStatuses.Allocated,
            AllocatedCopyId = c1.CopyId,
            AllocatedAt = allocAt,
            CollectionDeadline = allocAt.AddHours(24)
        };
        db.Reservations.Add(r1);
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."Reservations" ("ResourceId", "MemberId", "CreatedBy", "Status")
            VALUES ({res.ResourceId}, {m1.MemberId}, {g.StaffId}, 'Waiting');
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Reservations" ("ResourceId", "MemberId", "CreatedBy", "Status", "AllocatedCopyId", "AllocatedAt", "CollectionDeadline")
            VALUES ({res.ResourceId}, {m2.MemberId}, {g.StaffId}, 'Allocated', {c1.CopyId}, '2027-03-01T10:00:00Z', '2027-03-02T10:00:00Z');
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Reservations" ("ResourceId", "MemberId", "CreatedBy", "Status", "AllocatedCopyId", "AllocatedAt", "CollectionDeadline")
            VALUES ({res.ResourceId}, {m2.MemberId}, {g.StaffId}, 'Allocated', {c2.CopyId}, '2027-03-01T10:00:00Z', '2027-03-01T10:00:00Z');
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Reservations" ("ResourceId", "MemberId", "CreatedBy", "Status", "AllocatedCopyId")
            VALUES ({res.ResourceId}, {m2.MemberId}, {g.StaffId}, 'Waiting', {c2.CopyId});
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Reservations" ("ResourceId", "MemberId", "CreatedBy", "Status", "ClosedAt")
            VALUES ({res.ResourceId}, {m2.MemberId}, {g.StaffId}, 'Cancelled', '2027-03-01T12:00:00Z');
            """);

        // History preservation: Resource with reservation cannot be deleted
        await AssertPgFailsAsync($"""DELETE FROM public."Resources" WHERE "ResourceId" = {res.ResourceId};""");
        // Copy allocated in reservation cannot be deleted
        await AssertPgFailsAsync($"""DELETE FROM public."Copies" WHERE "CopyId" = {c1.CopyId};""");

        // Collected LoanItemId uniqueness
        var loan = new Loan { MemberId = m1.MemberId, CheckedOutBy = g.StaffId };
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        var li = new LoanItem { LoanId = loan.LoanId, CopyId = c1.CopyId, DueDate = new DateOnly(2027, 3, 15) };
        db.LoanItems.Add(li);
        await db.SaveChangesAsync();

        r1.Status = DomainConstants.ReservationStatuses.Collected;
        r1.LoanItemId = li.LoanItemId;
        r1.ClosedAt = allocAt.AddHours(2);
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."Reservations" ("ResourceId", "MemberId", "CreatedBy", "Status", "LoanItemId", "ClosedAt")
            VALUES ({res.ResourceId}, {m2.MemberId}, {g.StaffId}, 'Collected', {li.LoanItemId}, '2027-03-01T13:00:00Z');
            """);
    }

    // 15. CopyResolution checks & ReplacementCopyId uniqueness
    [Fact]
    public async Task CopyResolutionChecksAndReplacementUniquenessAreEnforced()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);
        var (res, c1, c2, _, _) = await CreateSampleEntitiesAsync(db, g, tag);
        var rep = new Copy { ResourceId = res.ResourceId };
        db.Copies.Add(rep);
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."CopyResolutions" ("CopyId", "CopyStatusBefore", "Decision", "Reason", "ResolvedBy")
            VALUES ({c1.CopyId}, 'Lost', 'Repair', 'Bad', {g.StaffId});
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."CopyResolutions" ("CopyId", "CopyStatusBefore", "Decision", "Reason", "ReplacementCopyId", "ResolvedBy")
            VALUES ({c1.CopyId}, 'Damaged', 'Replace', 'Bad', {rep.CopyId}, {g.StaffId});
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."CopyResolutions" ("CopyId", "CopyStatusBefore", "Decision", "Reason", "ReplacementCopyId", "ResolvedBy")
            VALUES ({c1.CopyId}, 'Lost', 'Replace', 'Missing rep', NULL, {g.StaffId});
            """);

        db.CopyResolutions.Add(new CopyResolution
        {
            CopyId = c1.CopyId,
            CopyStatusBefore = DomainConstants.ResolutionStatusesBefore.Lost,
            Decision = DomainConstants.ResolutionDecisions.Replace,
            Reason = "Replaced with new copy",
            ReplacementCopyId = rep.CopyId,
            ResolvedBy = g.StaffId
        });
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."CopyResolutions" ("CopyId", "CopyStatusBefore", "Decision", "Reason", "ReplacementCopyId", "ResolvedBy")
            VALUES ({c2.CopyId}, 'Lost', 'Replace', 'Dup rep', {rep.CopyId}, {g.StaffId});
            """);
    }

    // 16. EmailNotifications target, ReminderDate, AttemptCount, SentAt & uniqueness
    [Fact]
    public async Task EmailNotificationConstraintsAndIdempotencyIndexesAreEnforced()
    {
        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);
        var (res, c1, _, m1, _) = await CreateSampleEntitiesAsync(db, g, tag);

        var loan = new Loan { MemberId = m1.MemberId, CheckedOutBy = g.StaffId };
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        var li = new LoanItem { LoanId = loan.LoanId, CopyId = c1.CopyId, DueDate = new DateOnly(2027, 2, 1), Status = DomainConstants.LoanItemStatuses.Overdue };
        var rsv = new Reservation { ResourceId = res.ResourceId, MemberId = m1.MemberId, CreatedBy = g.StaffId, Status = DomainConstants.ReservationStatuses.Waiting };
        db.LoanItems.Add(li);
        db.Reservations.Add(rsv);
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."EmailNotifications" ("MemberId", "Type", "LoanItemId", "ReservationId", "ReminderDate", "Status", "AttemptCount")
            VALUES ({m1.MemberId}, 'OverdueReminder', {li.LoanItemId}, {rsv.ReservationId}, '2027-02-02', 'Pending', 0);
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."EmailNotifications" ("MemberId", "Type", "LoanItemId", "ReservationId", "ReminderDate", "Status", "AttemptCount")
            VALUES ({m1.MemberId}, 'OverdueReminder', {li.LoanItemId}, NULL, NULL, 'Pending', 0);
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."EmailNotifications" ("MemberId", "Type", "LoanItemId", "ReservationId", "ReminderDate", "Status", "AttemptCount")
            VALUES ({m1.MemberId}, 'HoldAvailable', NULL, {rsv.ReservationId}, '2027-02-02', 'Pending', 0);
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."EmailNotifications" ("MemberId", "Type", "LoanItemId", "ReservationId", "ReminderDate", "Status", "AttemptCount")
            VALUES ({m1.MemberId}, 'OverdueReminder', {li.LoanItemId}, NULL, '2027-02-02', 'Failed', 4);
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."EmailNotifications" ("MemberId", "Type", "LoanItemId", "ReservationId", "ReminderDate", "Status", "AttemptCount", "SentAt")
            VALUES ({m1.MemberId}, 'OverdueReminder', {li.LoanItemId}, NULL, '2027-02-02', 'Sent', 1, NULL);
            """);

        db.EmailNotifications.AddRange(
            new EmailNotification
            {
                MemberId = m1.MemberId,
                Type = DomainConstants.EmailTypes.OverdueReminder,
                LoanItemId = li.LoanItemId,
                ReminderDate = new DateOnly(2027, 2, 2),
                Status = DomainConstants.EmailStatuses.Pending,
                AttemptCount = 0
            },
            new EmailNotification
            {
                MemberId = m1.MemberId,
                Type = DomainConstants.EmailTypes.HoldAvailable,
                ReservationId = rsv.ReservationId,
                Status = DomainConstants.EmailStatuses.Pending,
                AttemptCount = 0
            });
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."EmailNotifications" ("MemberId", "Type", "LoanItemId", "ReservationId", "ReminderDate", "Status", "AttemptCount")
            VALUES ({m1.MemberId}, 'OverdueReminder', {li.LoanItemId}, NULL, '2027-02-02', 'Pending', 0);
            """);

        await AssertPgFailsAsync($"""
            INSERT INTO public."EmailNotifications" ("MemberId", "Type", "LoanItemId", "ReservationId", "ReminderDate", "Status", "AttemptCount")
            VALUES ({m1.MemberId}, 'HoldAvailable', NULL, {rsv.ReservationId}, NULL, 'Pending', 0);
            """);
    }

    // 17. LibrarySettings, status checks, loan history preservation & idempotent seeding
    [Fact]
    public async Task LibrarySettingsStatusChecksAndLoanHistoryProtectionAreEnforced()
    {
        await AssertPgFailsAsync("""INSERT INTO public."LibrarySettings" ("SettingId", "CollectionPeriodHours") VALUES (2, 24);""");
        await AssertPgFailsAsync("""INSERT INTO public."LibrarySettings" ("SettingId", "CollectionPeriodHours") VALUES (1, 0);""");

        await using var db = _fixture.CreateDbContext();
        var tag = Tag();
        var g = await CreateBaselineGraphAsync(db, tag);
        var (res, c1, _, m1, _) = await CreateSampleEntitiesAsync(db, g, tag);

        await AssertPgFailsAsync($"""
            INSERT INTO public."Resources" ("Title", "ResourceTypeId", "SubjectCategoryId", "PublicationYear", "Status", "ArchivedAt")
            VALUES ('Bad Arch', {g.ResourceTypeId}, {g.SubjectCategoryId}, 2020, 'Archived', NULL);
            """);
        await AssertPgFailsAsync($"""
            INSERT INTO public."MemberStatusHistory" ("MemberId", "OldStatus", "NewStatus", "Reason", "ChangedBy")
            VALUES ({m1.MemberId}, 'Active', 'Active', 'No change', {g.StaffId});
            """);

        var loan = new Loan { MemberId = m1.MemberId, CheckedOutBy = g.StaffId };
        db.Loans.Add(loan);
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."LoanItems" ("LoanId", "CopyId", "DueDate", "Status")
            VALUES ({loan.LoanId}, {c1.CopyId}, '2027-02-01', 'Closed');
            """);
        await AssertPgFailsAsync($"""
            INSERT INTO public."LoanItems" ("LoanId", "CopyId", "DueDate", "Status", "ReturnedAt", "OverdueDays", "ReturnCondition", "ReturnNote")
            VALUES ({loan.LoanId}, {c1.CopyId}, '2027-02-01', 'Closed', '2027-02-01T10:00:00Z', 0, 'Damaged', NULL);
            """);

        var li = new LoanItem
        {
            LoanId = loan.LoanId,
            CopyId = c1.CopyId,
            DueDate = new DateOnly(2027, 2, 1),
            Status = DomainConstants.LoanItemStatuses.Closed,
            ReturnedAt = DateTime.UtcNow,
            OverdueDays = 0,
            ReturnCondition = DomainConstants.ReturnConditions.Good,
            ReturnedBy = g.StaffId
        };
        db.LoanItems.Add(li);
        await db.SaveChangesAsync();

        await AssertPgFailsAsync($"""
            INSERT INTO public."RenewalRequests" ("LoanItemId", "Decision", "RejectionReason", "OldDueDate", "NewDueDate", "ProcessedBy")
            VALUES ({li.LoanItemId}, 'Rejected', NULL, '2027-02-01', NULL, {g.StaffId});
            """);
        await AssertPgFailsAsync($"""
            INSERT INTO public."RenewalRequests" ("LoanItemId", "Decision", "RejectionReason", "OldDueDate", "NewDueDate", "ProcessedBy")
            VALUES ({li.LoanItemId}, 'Approved', NULL, '2027-02-01', NULL, {g.StaffId});
            """);

        // BR-33: Loan history prevents deleting Resource
        await AssertPgFailsAsync($"""DELETE FROM public."Resources" WHERE "ResourceId" = {res.ResourceId};""");
    }

    // 18. Idempotent seeding on fresh isolated PostgreSQL database
    [Fact]
    public async Task DatabaseSeederIsIdempotentAndHashesBootstrapManager()
    {
        var seedDbName = $"ulms_seed_{Guid.NewGuid():N}";
        var baseBuilder = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString) { Database = "postgres" };
        var adminConn = baseBuilder.ConnectionString;
        baseBuilder.Database = seedDbName;
        var seedConn = baseBuilder.ConnectionString;

        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseNpgsql(seedConn, npgsql => npgsql.MigrationsAssembly(typeof(LibraryDbContext).Assembly.FullName))
            .Options;

        try
        {
            await using var db = new LibraryDbContext(options);
            await db.Database.MigrateAsync();

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["BootstrapManager:FullName"] = "Bootstrap Manager",
                    ["BootstrapManager:Username"] = "bootstrap_mgr",
                    ["BootstrapManager:Email"] = "mgr@haramaya.edu.et",
                    ["BootstrapManager:Password"] = "StrongTest#Pass123!"
                })
                .Build();

            await DatabaseSeeder.SeedAsync(db, config);
            await DatabaseSeeder.SeedAsync(db, config);

            Assert.Equal(2, await db.Roles.CountAsync());
            Assert.Equal(4, await db.ResourceTypes.CountAsync());
            Assert.Equal(8, await db.SubjectCategories.CountAsync());
            Assert.Equal(6, await db.MemberCategories.CountAsync());
            Assert.Equal(1, await db.LibrarySettings.CountAsync());
            Assert.Equal(1, await db.StaffUsers.CountAsync());

            var cats = await db.MemberCategories.ToDictionaryAsync(c => c.CategoryName, c => c.IdType);
            Assert.Equal("University", cats["Students"]);
            Assert.Equal("University", cats["Academic Staff"]);
            Assert.Equal("University", cats["Administrative Staff"]);
            Assert.Equal("National", cats["Researchers"]);
            Assert.Equal("National", cats["Visiting Scholars"]);
            Assert.Equal("National", cats["External Members"]);

            var settings = await db.LibrarySettings.SingleAsync();
            Assert.Equal(1, settings.SettingId);
            Assert.Equal(24, settings.CollectionPeriodHours);

            var mgr = await db.StaffUsers.SingleAsync();
            Assert.Equal("bootstrap_mgr", mgr.Username);
            Assert.NotEqual("StrongTest#Pass123!", mgr.PasswordHash);
            Assert.True(BCrypt.Net.BCrypt.Verify("StrongTest#Pass123!", mgr.PasswordHash));
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await using var conn = new NpgsqlConnection(adminConn);
            await conn.OpenAsync();
            await using (var terminateCmd = conn.CreateCommand())
            {
                terminateCmd.CommandText = $"""
                    SELECT pg_terminate_backend(pid)
                    FROM pg_stat_activity
                    WHERE datname = '{seedDbName}' AND pid <> pg_backend_pid();
                    """;
                await terminateCmd.ExecuteNonQueryAsync();
            }
            await using (var dropCmd = conn.CreateCommand())
            {
                dropCmd.CommandText = $"""DROP DATABASE IF EXISTS "{seedDbName}";""";
                await dropCmd.ExecuteNonQueryAsync();
            }
        }
    }
}
