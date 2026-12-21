using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Loans;
using Library.Application.DTOs.Members;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Library.Tests.Integration;

/// <summary>
/// Real PostgreSQL 16 integration and concurrency tests for Borrowing and Checkout Management
/// (US-11, BR-01, BR-04, BR-06, BR-11, BR-12, BR-13, BR-28, BR-32).
/// </summary>
public sealed class BorrowingCheckoutIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _dbName = $"ulms_loan_test_{Guid.NewGuid():N}";
    private string _adminConn = string.Empty;
    private string _dbConn = string.Empty;
    private ApiFoundationFactory _factory = null!;

    private const string ManagerUsername = "solomon.mgr";
    private const string ManagerPassword = "Manager#2027";
    private const string AssistantUsername = "rahel.asst";
    private const string AssistantPassword = "Assistant#2027";

    private int _assistantStaffId;
    private string _managerToken = string.Empty;
    private string _assistantToken = string.Empty;
    private int _bookTypeId;
    private int _csSubjectId;
    private int _externalCategoryId; // Seeded: MaxLoans=2, LoanDurationDays=14
    private int _studentsCategoryId; // Seeded: MaxLoans=4, LoanDurationDays=14

    public async Task InitializeAsync()
    {
        var baseConn =
            Environment.GetEnvironmentVariable("ULMS_TEST_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("ULMS_TEST_CONNECTION_STRING must be set.");

        var builder = new NpgsqlConnectionStringBuilder(baseConn) { Database = "postgres" };
        _adminConn = builder.ConnectionString;
        builder.Database = _dbName;
        _dbConn = builder.ConnectionString;

        _factory = new ApiFoundationFactory("Development", new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _dbConn,
            ["Database:SeedOnStartup"] = "false"
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        await db.Database.MigrateAsync();
        await DatabaseSeeder.SeedAsync(db);

        var roles = await db.Roles.ToDictionaryAsync(r => r.RoleName, r => r.RoleId);
        var manager = new StaffUser
        {
            FullName = "Solomon Hailu",
            Username = ManagerUsername,
            Email = "solomon@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(ManagerPassword),
            RoleId = roles[DomainConstants.RoleNames.Manager],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        var assistant = new StaffUser
        {
            FullName = "Rahel Mekonnen",
            Username = AssistantUsername,
            Email = "rahel@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(AssistantPassword),
            RoleId = roles[DomainConstants.RoleNames.Assistant],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        db.StaffUsers.AddRange(manager, assistant);
        await db.SaveChangesAsync();
        _assistantStaffId = assistant.StaffId;

        _bookTypeId = await db.ResourceTypes.Where(rt => rt.TypeName == "Book").Select(rt => rt.ResourceTypeId).SingleAsync();
        _csSubjectId = await db.SubjectCategories.Where(sc => sc.SubjectName == "Computer Science").Select(sc => sc.SubjectCategoryId).SingleAsync();
        _externalCategoryId = await db.MemberCategories.Where(mc => mc.CategoryName == "External Members").Select(mc => mc.MemberCategoryId).SingleAsync();
        _studentsCategoryId = await db.MemberCategories.Where(mc => mc.CategoryName == "Students").Select(mc => mc.MemberCategoryId).SingleAsync();

        using var client = _factory.CreateClient();
        _managerToken = await LoginAsync(client, ManagerUsername, ManagerPassword);
        _assistantToken = await LoginAsync(client, AssistantUsername, AssistantPassword);
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (!string.IsNullOrWhiteSpace(_adminConn))
        {
            NpgsqlConnection.ClearAllPools();
            await using var conn = new NpgsqlConnection(_adminConn);
            await conn.OpenAsync();
            await using (var terminateCmd = conn.CreateCommand())
            {
                terminateCmd.CommandText = $"""
                    SELECT pg_terminate_backend(pid)
                    FROM pg_stat_activity
                    WHERE datname = '{_dbName}' AND pid <> pg_backend_pid();
                    """;
                await terminateCmd.ExecuteNonQueryAsync();
            }
            await using (var dropCmd = conn.CreateCommand())
            {
                dropCmd.CommandText = $"""DROP DATABASE IF EXISTS "{_dbName}";""";
                await dropCmd.ExecuteNonQueryAsync();
            }
        }
    }

    private static async Task<string> LoginAsync(HttpClient client, string username, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            Username = username,
            Password = password
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions))!.AccessToken;
    }

    private HttpClient CreateAuthClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> SeedMemberAsync(int categoryId, string idType, string idNumber, string status = "Active")
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var m = new Member
        {
            IdType = idType,
            IdNumber = idNumber,
            FullName = $"Member {idNumber}",
            MemberCategoryId = categoryId,
            Email = $"{idNumber.ToLowerInvariant().Replace("/", "-")}@example.edu.et",
            Phone = "+251911000000",
            Status = status,
            RegisteredAt = DateTime.UtcNow
        };
        db.Members.Add(m);
        await db.SaveChangesAsync();
        return m.MemberId;
    }

    private async Task<(int ResourceId, List<int> CopyIds)> SeedResourceWithCopiesAsync(
        string title,
        string resourceStatus,
        params (string? Barcode, string Status)[] copies)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var r = new Resource
        {
            Title = title,
            ResourceTypeId = _bookTypeId,
            SubjectCategoryId = _csSubjectId,
            PublicationYear = 2024,
            Status = resourceStatus,
            ArchivedAt = resourceStatus == DomainConstants.ResourceStatuses.Archived ? DateTime.UtcNow : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Resources.Add(r);
        await db.SaveChangesAsync();

        var ids = new List<int>();
        foreach (var (barcode, status) in copies)
        {
            var c = new Copy
            {
                ResourceId = r.ResourceId,
                Barcode = barcode,
                Status = status,
                CreatedAt = DateTime.UtcNow
            };
            db.Copies.Add(c);
            await db.SaveChangesAsync();
            ids.Add(c.CopyId);
        }

        return (r.ResourceId, ids);
    }

    [Fact]
    public async Task AnonymousUsersReceive401OnLoanEndpoints()
    {
        using var anon = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/v1/loans", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/loans")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/loans/1")).StatusCode);
    }

    [Fact]
    public async Task Checkout_ValidMultiCopyMixedIdAndBarcodeCreatesReceiptAndUpdatesCopies()
    {
        using var assistant = CreateAuthClient(_assistantToken);
        var clock = _factory.Services.GetRequiredService<IClock>();
        var memberId = await SeedMemberAsync(_studentsCategoryId, DomainConstants.IdTypes.University, "HU-CHK-001");
        var (_, copyIds) = await SeedResourceWithCopiesAsync(
            "Operating Systems",
            DomainConstants.ResourceStatuses.Active,
            ("BC-OS-001", DomainConstants.CopyStatuses.Available),
            ("BC-OS-002", DomainConstants.CopyStatuses.Available));

        var resp = await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto
        {
            MemberId = memberId,
            CopyIds = [copyIds[0]],
            Barcodes = ["BC-OS-002"]
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var receipt = await resp.Content.ReadFromJsonAsync<LoanReceiptDto>(JsonOptions);
        Assert.NotNull(receipt);
        Assert.True(receipt.LoanId > 0);
        Assert.Equal(memberId, receipt.MemberId);
        Assert.Equal(_assistantStaffId, receipt.CheckedOutBy);
        Assert.Equal(14, receipt.LoanDurationDays);
        Assert.Equal(2, receipt.Items.Count);
        Assert.All(receipt.Items, item =>
        {
            Assert.Equal(DomainConstants.LoanItemStatuses.Active, item.Status);
            Assert.Equal(0, item.RenewalCount);
            Assert.Equal(clock.LibraryToday.AddDays(14), item.DueDate);
        });

        // Verify both copies are now Borrowed in PostgreSQL
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var statuses = await db.Copies.Where(c => copyIds.Contains(c.CopyId)).Select(c => c.Status).ToListAsync();
            Assert.All(statuses, s => Assert.Equal(DomainConstants.CopyStatuses.Borrowed, s));
        }

        // Duplicate same copy via CopyId + Barcode rejected with 400
        var (_, extraCopies) = await SeedResourceWithCopiesAsync(
            "Compilers",
            DomainConstants.ResourceStatuses.Active,
            ("BC-CMP-1", DomainConstants.CopyStatuses.Available));
        Assert.Equal(HttpStatusCode.BadRequest, (await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto
        {
            MemberId = memberId,
            CopyIds = [extraCopies[0]],
            Barcodes = ["BC-CMP-1"]
        })).StatusCode);

        // Retrieve receipt & list
        var getResp = await assistant.GetFromJsonAsync<LoanReceiptDto>($"/api/v1/loans/{receipt.LoanId}", JsonOptions);
        Assert.Equal(receipt.LoanId, getResp!.LoanId);
        var listResp = await assistant.GetFromJsonAsync<PagedResult<LoanSummaryDto>>($"/api/v1/loans?memberId={memberId}", JsonOptions);
        Assert.Single(listResp!.Items);
    }

    [Fact]
    public async Task Checkout_EnforcesEligibilityLimitOverdueAndAtomicRollback()
    {
        using var assistant = CreateAuthClient(_assistantToken);

        var activeMember = await SeedMemberAsync(_externalCategoryId, DomainConstants.IdTypes.National, "NAT-EXT-01"); // MaxLoans=2
        var suspendedMember = await SeedMemberAsync(_studentsCategoryId, DomainConstants.IdTypes.University, "HU-SUSP-01", DomainConstants.MemberStatuses.Suspended);
        var inactiveMember = await SeedMemberAsync(_studentsCategoryId, DomainConstants.IdTypes.University, "HU-INACT-01", DomainConstants.MemberStatuses.Inactive);

        var (_, availCopies) = await SeedResourceWithCopiesAsync(
            "Distributed Systems",
            DomainConstants.ResourceStatuses.Active,
            (null, DomainConstants.CopyStatuses.Available),
            (null, DomainConstants.CopyStatuses.Available),
            (null, DomainConstants.CopyStatuses.Available));
        var (_, damagedCopies) = await SeedResourceWithCopiesAsync(
            "Damaged Book",
            DomainConstants.ResourceStatuses.Active,
            (null, DomainConstants.CopyStatuses.Damaged));
        var (_, archivedResCopies) = await SeedResourceWithCopiesAsync(
            "Archived Book",
            DomainConstants.ResourceStatuses.Archived,
            (null, DomainConstants.CopyStatuses.Available));

        // Nonexistent member -> 404
        Assert.Equal(HttpStatusCode.NotFound, (await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = 99999, CopyIds = [availCopies[0]] })).StatusCode);

        // Unknown barcode -> 404
        Assert.Equal(HttpStatusCode.NotFound, (await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = activeMember, Barcodes = ["DOES-NOT-EXIST"] })).StatusCode);

        // Suspended & Inactive -> 409
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = suspendedMember, CopyIds = [availCopies[0]] })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = inactiveMember, CopyIds = [availCopies[0]] })).StatusCode);

        // Unavailable copy & archived resource -> 409
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = activeMember, CopyIds = [damagedCopies[0]] })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = activeMember, CopyIds = [archivedResCopies[0]] })).StatusCode);

        // Borrowing limit exceeded (External Members MaxLoans = 2, requesting 3) -> 409
        var overLimit = await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = activeMember, CopyIds = availCopies });
        Assert.Equal(HttpStatusCode.Conflict, overLimit.StatusCode);
        Assert.Contains("Limit of 2 loans exceeded", await overLimit.Content.ReadAsStringAsync());

        // Atomic rollback: 1 Available + 1 Damaged in same request -> 409, zero Loan created, Available stays Available!
        var rollbackResp = await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto
        {
            MemberId = activeMember,
            CopyIds = [availCopies[0], damagedCopies[0]]
        });
        Assert.Equal(HttpStatusCode.Conflict, rollbackResp.StatusCode);
        Assert.Contains($"Copy {damagedCopies[0]} is not available", await rollbackResp.Content.ReadAsStringAsync());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            Assert.Equal(0, await db.Loans.CountAsync(l => l.MemberId == activeMember));
            var copy0 = await db.Copies.AsNoTracking().SingleAsync(c => c.CopyId == availCopies[0]);
            Assert.Equal(DomainConstants.CopyStatuses.Available, copy0.Status);
        }

        // Overdue loan blocks borrowing (BR-32)
        var overdueMember = await SeedMemberAsync(_studentsCategoryId, DomainConstants.IdTypes.University, "HU-OVD-01");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var loan = new Loan { MemberId = overdueMember, CheckedOutBy = _assistantStaffId, CheckoutAt = DateTime.UtcNow.AddDays(-20) };
            db.Loans.Add(loan);
            await db.SaveChangesAsync();
            db.LoanItems.Add(new LoanItem
            {
                LoanId = loan.LoanId,
                CopyId = availCopies[1],
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
                RenewalCount = 0,
                Status = DomainConstants.LoanItemStatuses.Active // even before daily OverdueJob runs!
            });
            (await db.Copies.SingleAsync(c => c.CopyId == availCopies[1])).Status = DomainConstants.CopyStatuses.Borrowed;
            await db.SaveChangesAsync();
        }

        var blockedByOverdue = await assistant.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto
        {
            MemberId = overdueMember,
            CopyIds = [availCopies[2]]
        });
        Assert.Equal(HttpStatusCode.Conflict, blockedByOverdue.StatusCode);
        Assert.Contains("overdue loan", await blockedByOverdue.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ConcurrentCheckoutForSameCopy_AllowsExactlyOneWinner()
    {
        var member1 = await SeedMemberAsync(_studentsCategoryId, DomainConstants.IdTypes.University, "HU-RACE-C1");
        var member2 = await SeedMemberAsync(_studentsCategoryId, DomainConstants.IdTypes.University, "HU-RACE-C2");
        var (_, copies) = await SeedResourceWithCopiesAsync(
            "Concurrency Book",
            DomainConstants.ResourceStatuses.Active,
            ("BC-RACE-1", DomainConstants.CopyStatuses.Available));

        using var c1 = CreateAuthClient(_assistantToken);
        using var c2 = CreateAuthClient(_managerToken);

        var responses = await Task.WhenAll(
            c1.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = member1, CopyIds = [copies[0]] }),
            c2.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = member2, CopyIds = [copies[0]] }));

        var codes = responses.Select(r => r.StatusCode).OrderBy(s => (int)s).ToArray();
        Assert.Equal(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }, codes);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        Assert.Equal(1, await db.LoanItems.CountAsync(li => li.CopyId == copies[0] && li.Status != DomainConstants.LoanItemStatuses.Closed));
        Assert.Equal(DomainConstants.CopyStatuses.Borrowed, (await db.Copies.AsNoTracking().SingleAsync(c => c.CopyId == copies[0])).Status);
    }

    [Fact]
    public async Task ConcurrentCheckoutForSameMember_NeverExceedsMaxLoans()
    {
        // External Members: MaxLoans = 2. Pre-loan 1 copy, then fire 2 concurrent checkouts of 1 copy each.
        var memberId = await SeedMemberAsync(_externalCategoryId, DomainConstants.IdTypes.National, "NAT-RACE-LIM");
        var (_, copies) = await SeedResourceWithCopiesAsync(
            "Limit Book",
            DomainConstants.ResourceStatuses.Active,
            (null, DomainConstants.CopyStatuses.Available),
            (null, DomainConstants.CopyStatuses.Available),
            (null, DomainConstants.CopyStatuses.Available));

        using var setupClient = CreateAuthClient(_assistantToken);
        Assert.Equal(HttpStatusCode.Created, (await setupClient.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto
        {
            MemberId = memberId,
            CopyIds = [copies[0]]
        })).StatusCode);

        using var c1 = CreateAuthClient(_assistantToken);
        using var c2 = CreateAuthClient(_managerToken);

        var responses = await Task.WhenAll(
            c1.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = memberId, CopyIds = [copies[1]] }),
            c2.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto { MemberId = memberId, CopyIds = [copies[2]] }));

        var codes = responses.Select(r => r.StatusCode).OrderBy(s => (int)s).ToArray();
        Assert.Equal(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }, codes);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        Assert.Equal(2, await db.LoanItems.CountAsync(li => li.Loan.MemberId == memberId && li.Status != DomainConstants.LoanItemStatuses.Closed));
    }

    [Fact]
    public async Task ConcurrentCheckoutAndDeactivate_NeverLeavesInactiveMemberWithOpenLoan()
    {
        var memberId = await SeedMemberAsync(_studentsCategoryId, DomainConstants.IdTypes.University, "HU-RACE-STAT");
        var (_, copies) = await SeedResourceWithCopiesAsync(
            "Status Race Book",
            DomainConstants.ResourceStatuses.Active,
            (null, DomainConstants.CopyStatuses.Available));

        using var checkoutClient = CreateAuthClient(_assistantToken);
        using var managerClient = CreateAuthClient(_managerToken);

        var checkoutTask = checkoutClient.PostAsJsonAsync("/api/v1/loans", new CheckoutRequestDto
        {
            MemberId = memberId,
            CopyIds = [copies[0]]
        });
        var deactivateTask = managerClient.PutAsJsonAsync($"/api/v1/members/{memberId}/deactivate", new ChangeMemberStatusRequestDto
        {
            Reason = "Graduated"
        });

        await Task.WhenAll(checkoutTask, deactivateTask);

        // One operation wins and the other MUST see the serialized state and conflict (409).
        var codes = new[] { checkoutTask.Result.StatusCode, deactivateTask.Result.StatusCode };
        Assert.Contains(HttpStatusCode.Conflict, codes);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var member = await db.Members.AsNoTracking().SingleAsync(m => m.MemberId == memberId);
        var openLoans = await db.LoanItems.CountAsync(li => li.Loan.MemberId == memberId && li.Status != DomainConstants.LoanItemStatuses.Closed);

        // Invariant: NEVER Inactive with an open loan!
        Assert.False(member.Status == DomainConstants.MemberStatuses.Inactive && openLoans > 0);
        Assert.True((member.Status == DomainConstants.MemberStatuses.Inactive && openLoans == 0) ||
                    (member.Status == DomainConstants.MemberStatuses.Active && openLoans == 1));
    }
}
