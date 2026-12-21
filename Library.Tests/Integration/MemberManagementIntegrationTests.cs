using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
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
/// End-to-end PostgreSQL 16 integration tests for Member Management and Status Administration
/// (US-09, US-10, BR-01..BR-03, BR-05, BR-07, BR-08, Addendum 2.1).
/// </summary>
public sealed class MemberManagementIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _dbName = $"ulms_mem_test_{Guid.NewGuid():N}";
    private string _adminConn = string.Empty;
    private string _dbConn = string.Empty;
    private ApiFoundationFactory _factory = null!;

    private const string ManagerUsername = "girma.mgr";
    private const string ManagerPassword = "Manager#2027";
    private const string AssistantUsername = "helen.asst";
    private const string AssistantPassword = "Assistant#2027";

    private int _managerStaffId;
    private int _assistantStaffId;
    private string _managerToken = string.Empty;
    private string _assistantToken = string.Empty;
    private int _studentsCategoryId;
    private int _academicStaffCategoryId;
    private int _researchersCategoryId;
    private int _bookTypeId;
    private int _csSubjectId;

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
            FullName = "Girma Tesfaye",
            Username = ManagerUsername,
            Email = "girma@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(ManagerPassword),
            RoleId = roles[DomainConstants.RoleNames.Manager],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        var assistant = new StaffUser
        {
            FullName = "Helen Desta",
            Username = AssistantUsername,
            Email = "helen@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(AssistantPassword),
            RoleId = roles[DomainConstants.RoleNames.Assistant],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        db.StaffUsers.AddRange(manager, assistant);
        await db.SaveChangesAsync();
        _managerStaffId = manager.StaffId;
        _assistantStaffId = assistant.StaffId;

        _studentsCategoryId = await db.MemberCategories.Where(c => c.CategoryName == "Students").Select(c => c.MemberCategoryId).SingleAsync();
        _academicStaffCategoryId = await db.MemberCategories.Where(c => c.CategoryName == "Academic Staff").Select(c => c.MemberCategoryId).SingleAsync();
        _researchersCategoryId = await db.MemberCategories.Where(c => c.CategoryName == "Researchers").Select(c => c.MemberCategoryId).SingleAsync();
        _bookTypeId = await db.ResourceTypes.Where(rt => rt.TypeName == "Book").Select(rt => rt.ResourceTypeId).SingleAsync();
        _csSubjectId = await db.SubjectCategories.Where(sc => sc.SubjectName == "Computer Science").Select(sc => sc.SubjectCategoryId).SingleAsync();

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
        var login = await resp.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
        return login!.AccessToken;
    }

    private HttpClient CreateAuthClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task AnonymousUsersReceive401AndCatalogRemainsPublic()
    {
        using var anon = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/api/v1/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/members")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/members/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/v1/members", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/members/1", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/members/1/suspend", new { reason = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/members/1/lift-suspension", new { reason = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/members/1/deactivate", new { reason = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/members/1/reactivate", new { reason = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/members/1/status-history")).StatusCode);
    }

    [Fact]
    public async Task Registration_EnforcesCompositeIdentityCompatibilityImmutabilityAndConcurrency()
    {
        using var assistant = CreateAuthClient(_assistantToken);

        // Invalid category ID -> 400
        Assert.Equal(HttpStatusCode.BadRequest, (await assistant.PostAsJsonAsync("/api/v1/members", new RegisterMemberRequestDto
        {
            IdType = DomainConstants.IdTypes.University,
            IdNumber = "HU-BADCAT",
            FullName = "Bad Category",
            MemberCategoryId = 99999,
            Email = "bad@haramaya.edu.et",
            Phone = "+251911000001"
        })).StatusCode);

        // IdType / Category mismatch -> 400
        Assert.Equal(HttpStatusCode.BadRequest, (await assistant.PostAsJsonAsync("/api/v1/members", new RegisterMemberRequestDto
        {
            IdType = DomainConstants.IdTypes.National,
            IdNumber = "NAT-MISMATCH",
            FullName = "Mismatch Member",
            MemberCategoryId = _studentsCategoryId,
            Email = "mismatch@haramaya.edu.et",
            Phone = "+251911000002"
        })).StatusCode);

        // Valid University member registration -> 201 Active
        var createReq = new RegisterMemberRequestDto
        {
            IdType = DomainConstants.IdTypes.University,
            IdNumber = "SHARED-001",
            FullName = "Dawit Mulugeta",
            MemberCategoryId = _studentsCategoryId,
            Email = "dawit@haramaya.edu.et",
            Phone = "+251911111111"
        };
        var createResp = await assistant.PostAsJsonAsync("/api/v1/members", createReq);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var uniMember = await createResp.Content.ReadFromJsonAsync<MemberDetailDto>(JsonOptions);
        Assert.NotNull(uniMember);
        Assert.Equal(DomainConstants.MemberStatuses.Active, uniMember.Status);
        Assert.Equal("Students", uniMember.MemberCategoryName);

        // Duplicate (IdType, IdNumber) -> 409
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync("/api/v1/members", createReq)).StatusCode);

        // Same IdNumber under different IdType (National) -> 201 (Addendum 2.1)
        var natResp = await assistant.PostAsJsonAsync("/api/v1/members", new RegisterMemberRequestDto
        {
            IdType = DomainConstants.IdTypes.National,
            IdNumber = "SHARED-001",
            FullName = "Sara Yohannes",
            MemberCategoryId = _researchersCategoryId,
            Email = "sara@research.org",
            Phone = "+251922222222"
        });
        Assert.Equal(HttpStatusCode.Created, natResp.StatusCode);

        // Concurrent duplicate registration: exactly 1 succeeds (201) and 1 conflicts (409)
        var raceReq = new RegisterMemberRequestDto
        {
            IdType = DomainConstants.IdTypes.University,
            IdNumber = "RACE-ID-777",
            FullName = "Race Candidate",
            MemberCategoryId = _studentsCategoryId,
            Email = "race@haramaya.edu.et",
            Phone = "+251933333333"
        };
        using var c1 = CreateAuthClient(_assistantToken);
        using var c2 = CreateAuthClient(_managerToken);
        var raceResults = await Task.WhenAll(
            c1.PostAsJsonAsync("/api/v1/members", raceReq),
            c2.PostAsJsonAsync("/api/v1/members", raceReq));
        var statuses = raceResults.Select(r => r.StatusCode).OrderBy(s => (int)s).ToArray();
        Assert.Equal(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }, statuses);

        // Search & filter
        var bySearch = await assistant.GetFromJsonAsync<PagedResult<MemberSummaryDto>>("/api/v1/members?search=sara", JsonOptions);
        Assert.Single(bySearch!.Items);
        var byCategory = await assistant.GetFromJsonAsync<PagedResult<MemberSummaryDto>>($"/api/v1/members?memberCategoryId={_researchersCategoryId}", JsonOptions);
        Assert.Single(byCategory!.Items);

        // Update matching category (Students -> Academic Staff) succeeds and ignores extra immutable fields
        var updResp = await assistant.PutAsJsonAsync($"/api/v1/members/{uniMember.MemberId}", new
        {
            fullName = "Dawit Mulugeta (Staff)",
            memberCategoryId = _academicStaffCategoryId,
            email = "dawit.staff@haramaya.edu.et",
            phone = "+251944444444",
            idType = "National",
            idNumber = "TAMPERED-999"
        });
        Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);
        var updated = await updResp.Content.ReadFromJsonAsync<MemberDetailDto>(JsonOptions);
        Assert.Equal(DomainConstants.IdTypes.University, updated!.IdType);
        Assert.Equal("SHARED-001", updated.IdNumber);
        Assert.Equal("Academic Staff", updated.MemberCategoryName);

        // Switching to a category with incompatible IdType is blocked (409 Conflict)
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PutAsJsonAsync($"/api/v1/members/{uniMember.MemberId}", new UpdateMemberRequestDto
        {
            FullName = "Dawit Mulugeta (Staff)",
            MemberCategoryId = _researchersCategoryId,
            Email = "dawit.staff@haramaya.edu.et",
            Phone = "+251944444444"
        })).StatusCode);
    }

    [Fact]
    public async Task StatusTransitions_EnforceRbacUnreturnedLoansAtomicHistoryAndRollback()
    {
        using var assistant = CreateAuthClient(_assistantToken);
        using var manager = CreateAuthClient(_managerToken);

        var member = (await (await assistant.PostAsJsonAsync("/api/v1/members", new RegisterMemberRequestDto
        {
            IdType = DomainConstants.IdTypes.University,
            IdNumber = "HU-STAT-001",
            FullName = "Eleni Worku",
            MemberCategoryId = _studentsCategoryId,
            Email = "eleni@haramaya.edu.et",
            Phone = "+251955555555"
        })).Content.ReadFromJsonAsync<MemberDetailDto>(JsonOptions))!;

        // 1. Seed an open loan item -> suspend and deactivate MUST fail (409) with zero history rows
        int loanItemId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var resource = new Resource
            {
                Title = "Database Internals",
                ResourceTypeId = _bookTypeId,
                SubjectCategoryId = _csSubjectId,
                PublicationYear = 2023,
                Status = DomainConstants.ResourceStatuses.Active,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.Resources.Add(resource);
            await db.SaveChangesAsync();

            var copy = new Copy
            {
                ResourceId = resource.ResourceId,
                Barcode = "BC-MEM-TEST-1",
                Status = DomainConstants.CopyStatuses.Borrowed,
                CreatedAt = DateTime.UtcNow
            };
            db.Copies.Add(copy);
            await db.SaveChangesAsync();

            var loan = new Loan { MemberId = member.MemberId, CheckedOutBy = _managerStaffId, CheckoutAt = DateTime.UtcNow };
            db.Loans.Add(loan);
            await db.SaveChangesAsync();

            var item = new LoanItem
            {
                LoanId = loan.LoanId,
                CopyId = copy.CopyId,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14)),
                RenewalCount = 0,
                Status = DomainConstants.LoanItemStatuses.Active
            };
            db.LoanItems.Add(item);
            await db.SaveChangesAsync();
            loanItemId = item.LoanItemId;
        }

        var blockedSuspend = await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/suspend", new ChangeMemberStatusRequestDto { Reason = "Unreturned check" });
        Assert.Equal(HttpStatusCode.Conflict, blockedSuspend.StatusCode);
        Assert.Contains("unreturned loan(s)", await blockedSuspend.Content.ReadAsStringAsync());

        var blockedDeactivate = await manager.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/deactivate", new ChangeMemberStatusRequestDto { Reason = "Leaving school" });
        Assert.Equal(HttpStatusCode.Conflict, blockedDeactivate.StatusCode);
        Assert.Contains("unreturned loan(s)", await blockedDeactivate.Content.ReadAsStringAsync());

        var emptyHistory = await assistant.GetFromJsonAsync<List<MemberStatusHistoryItemDto>>($"/api/v1/members/{member.MemberId}/status-history", JsonOptions);
        Assert.Empty(emptyHistory!);

        // Close loan item
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var item = await db.LoanItems.SingleAsync(li => li.LoanItemId == loanItemId);
            item.Status = DomainConstants.LoanItemStatuses.Closed;
            item.ReturnedAt = DateTime.UtcNow;
            item.ReturnCondition = DomainConstants.ReturnConditions.Good;
            item.OverdueDays = 0;
            item.ReturnedBy = _managerStaffId;
            await db.SaveChangesAsync();
        }

        // 2. Atomic rollback proof: invalid ChangedBy FK fails history insert and rolls back member status!
        using (var scope = _factory.Services.CreateScope())
        {
            var memberService = scope.ServiceProvider.GetRequiredService<IMemberService>();
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            await Assert.ThrowsAsync<DbUpdateException>(() => memberService.SuspendAsync(
                member.MemberId,
                new ChangeMemberStatusRequestDto { Reason = "Should roll back" },
                changedByStaffId: 999999));

            var stillActive = await db.Members.AsNoTracking().SingleAsync(m => m.MemberId == member.MemberId);
            Assert.Equal(DomainConstants.MemberStatuses.Active, stillActive.Status);
            Assert.Empty(await db.MemberStatusHistory.AsNoTracking().Where(h => h.MemberId == member.MemberId).ToListAsync());
        }

        // 3. Assistant suspends Active -> Suspended (200); duplicate suspend -> 409; Assistant cannot deactivate/reactivate (403)
        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/suspend", new ChangeMemberStatusRequestDto { Reason = "Repeated late returns" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/suspend", new ChangeMemberStatusRequestDto { Reason = "Duplicate" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/deactivate", new ChangeMemberStatusRequestDto { Reason = "Unauthorized" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/reactivate", new ChangeMemberStatusRequestDto { Reason = "Unauthorized" })).StatusCode);

        // 4. Assistant lifts suspension Suspended -> Active (200); invalid lift on Active -> 409
        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/lift-suspension", new ChangeMemberStatusRequestDto { Reason = "Cleared by desk" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/lift-suspension", new ChangeMemberStatusRequestDto { Reason = "Already active" })).StatusCode);

        // 5. Manager deactivates Active -> Inactive (200); lift-suspension on Inactive -> 409; double deactivate -> 409
        Assert.Equal(HttpStatusCode.OK, (await manager.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/deactivate", new ChangeMemberStatusRequestDto { Reason = "Graduated" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/lift-suspension", new ChangeMemberStatusRequestDto { Reason = "Wrong endpoint" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await manager.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/deactivate", new ChangeMemberStatusRequestDto { Reason = "Already inactive" })).StatusCode);

        // 6. Manager reactivates Inactive -> Active (200); double reactivate -> 409
        Assert.Equal(HttpStatusCode.OK, (await manager.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/reactivate", new ChangeMemberStatusRequestDto { Reason = "Returned for MSc" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await manager.PutAsJsonAsync($"/api/v1/members/{member.MemberId}/reactivate", new ChangeMemberStatusRequestDto { Reason = "Already active" })).StatusCode);

        // 7. Verify exact 4 immutable audit history rows (newest first)
        var history = await assistant.GetFromJsonAsync<List<MemberStatusHistoryItemDto>>($"/api/v1/members/{member.MemberId}/status-history", JsonOptions);
        Assert.NotNull(history);
        Assert.Equal(4, history.Count);

        Assert.Equal("Inactive", history[0].OldStatus);
        Assert.Equal("Active", history[0].NewStatus);
        Assert.Equal(_managerStaffId, history[0].ChangedBy);
        Assert.Equal("Girma Tesfaye", history[0].ChangedByName);

        Assert.Equal("Active", history[1].OldStatus);
        Assert.Equal("Inactive", history[1].NewStatus);
        Assert.Equal(_managerStaffId, history[1].ChangedBy);

        Assert.Equal("Suspended", history[2].OldStatus);
        Assert.Equal("Active", history[2].NewStatus);
        Assert.Equal(_assistantStaffId, history[2].ChangedBy);
        Assert.Equal("Helen Desta", history[2].ChangedByName);

        Assert.Equal("Active", history[3].OldStatus);
        Assert.Equal("Suspended", history[3].NewStatus);
        Assert.Equal(_assistantStaffId, history[3].ChangedBy);
    }
}
