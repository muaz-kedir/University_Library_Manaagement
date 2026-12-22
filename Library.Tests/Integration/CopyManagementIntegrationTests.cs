using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Authors;
using Library.Application.DTOs.Copies;
using Library.Application.DTOs.CopyResolutions;
using Library.Application.DTOs.Resources;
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
/// End-to-end PostgreSQL 16 integration tests for Physical Copy Management (US-07, BR-09, BR-10, BR-11, BR-21)
/// and Manager-only permanent resource deletion (US-08, BR-27, BR-28, BR-33).
/// </summary>
public sealed class CopyManagementIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _dbName = $"ulms_copy_test_{Guid.NewGuid():N}";
    private string _adminConn = string.Empty;
    private string _dbConn = string.Empty;
    private ApiFoundationFactory _factory = null!;

    private const string ManagerUsername = "bekele.mgr";
    private const string ManagerPassword = "Manager#2027";
    private const string AssistantUsername = "tigist.asst";
    private const string AssistantPassword = "Assistant#2027";

    private int _managerStaffId;
    private string _managerToken = string.Empty;
    private string _assistantToken = string.Empty;
    private int _bookTypeId;
    private int _csSubjectId;
    private int _studentCategoryId;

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
            FullName = "Bekele Tadesse",
            Username = ManagerUsername,
            Email = "bekele@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(ManagerPassword),
            RoleId = roles[DomainConstants.RoleNames.Manager],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        var assistant = new StaffUser
        {
            FullName = "Tigist Alemayehu",
            Username = AssistantUsername,
            Email = "tigist@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(AssistantPassword),
            RoleId = roles[DomainConstants.RoleNames.Assistant],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        db.StaffUsers.AddRange(manager, assistant);
        await db.SaveChangesAsync();
        _managerStaffId = manager.StaffId;

        _bookTypeId = await db.ResourceTypes.Where(rt => rt.TypeName == "Book").Select(rt => rt.ResourceTypeId).SingleAsync();
        _csSubjectId = await db.SubjectCategories.Where(sc => sc.SubjectName == "Computer Science").Select(sc => sc.SubjectCategoryId).SingleAsync();
        _studentCategoryId = await db.MemberCategories.Where(mc => mc.CategoryName == "Students").Select(mc => mc.MemberCategoryId).SingleAsync();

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
        Assert.NotNull(login);
        return login.AccessToken;
    }

    private HttpClient CreateAuthClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<ResourceDetailDto> CreateResourceAsync(HttpClient client, string title, string shelfLocation = "CS-B-12", int[]? authorIds = null)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/resources", new CreateResourceRequestDto
        {
            Title = title,
            ResourceTypeId = _bookTypeId,
            SubjectCategoryId = _csSubjectId,
            PublicationYear = 2024,
            ShelfLocation = shelfLocation,
            AuthorIds = authorIds
        });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<ResourceDetailDto>(JsonOptions))!;
    }

    [Fact]
    public async Task AnonymousUsersReceive401OnCopyAndDeleteEndpoints()
    {
        using var anon = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/copies")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/copies/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/resources/1/copies")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/v1/resources/1/copies", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/copies/1", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.DeleteAsync("/api/v1/resources/1")).StatusCode);
    }

    [Fact]
    public async Task CopyRegistrationUpdateBarcodeUniquenessAndStatusProtectionWorkEndToEnd()
    {
        using var assistant = CreateAuthClient(_assistantToken);
        using var anon = _factory.CreateClient();

        var resource = await CreateResourceAsync(assistant, "Design Patterns", "SE-A-02");

        // Register first copy with barcode (trimmed)
        var c1Resp = await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/copies", new CreateCopyRequestDto
        {
            Barcode = "  BC-HU-1001  ",
            Notes = "First edition hardcover"
        });
        Assert.Equal(HttpStatusCode.Created, c1Resp.StatusCode);
        var c1 = await c1Resp.Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions);
        Assert.NotNull(c1);
        Assert.Equal("BC-HU-1001", c1.Barcode);
        Assert.Equal(DomainConstants.CopyStatuses.Available, c1.Status);
        Assert.Equal("SE-A-02", c1.ResourceShelfLocation);
        Assert.Equal("Design Patterns", c1.ResourceTitle);

        // Multiple copies with null/blank barcodes succeed under partial unique index
        var c2 = (await (await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/copies", new CreateCopyRequestDto
        {
            Barcode = null,
            Notes = "Unbarcoded copy A"
        })).Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;
        var c3 = (await (await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/copies", new CreateCopyRequestDto
        {
            Barcode = "   ",
            Notes = "Unbarcoded copy B"
        })).Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;
        Assert.Null(c2.Barcode);
        Assert.Null(c3.Barcode);

        // Duplicate barcode rejected with exact SRS message (BR-10, US-07 AC2)
        var dupResp = await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/copies", new CreateCopyRequestDto
        {
            Barcode = "BC-HU-1001"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
        var dupBody = await dupResp.Content.ReadAsStringAsync();
        Assert.Contains($"Barcode already assigned to copy {c1.CopyId}", dupBody);

        // Nonexistent resource returns 404
        Assert.Equal(HttpStatusCode.NotFound, (await assistant.PostAsJsonAsync("/api/v1/resources/99999/copies", new CreateCopyRequestDto())).StatusCode);

        // Update copy barcode/notes; duplicate barcode on update also returns exact message
        var updConflict = await assistant.PutAsJsonAsync($"/api/v1/copies/{c2.CopyId}", new UpdateCopyRequestDto
        {
            Barcode = "BC-HU-1001",
            Notes = "Attempting steal"
        });
        Assert.Equal(HttpStatusCode.Conflict, updConflict.StatusCode);
        Assert.Contains($"Barcode already assigned to copy {c1.CopyId}", await updConflict.Content.ReadAsStringAsync());

        // Self-update keeping same barcode succeeds
        var selfUpd = await assistant.PutAsJsonAsync($"/api/v1/copies/{c1.CopyId}", new UpdateCopyRequestDto
        {
            Barcode = "BC-HU-1001",
            Notes = "Updated note"
        });
        Assert.Equal(HttpStatusCode.OK, selfUpd.StatusCode);
        var selfDto = await selfUpd.Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions);
        Assert.Equal("Updated note", selfDto!.Notes);

        // Search by numeric CopyId, Barcode, and Resource Title
        var byId = await assistant.GetFromJsonAsync<PagedResult<CopyResponseDto>>($"/api/v1/copies?search={c1.CopyId}", JsonOptions);
        Assert.Contains(byId!.Items, c => c.CopyId == c1.CopyId);
        var byBarcode = await assistant.GetFromJsonAsync<PagedResult<CopyResponseDto>>("/api/v1/copies?search=hu-1001", JsonOptions);
        Assert.Single(byBarcode!.Items);
        var byTitle = await assistant.GetFromJsonAsync<PagedResult<CopyResponseDto>>("/api/v1/copies?search=design%20patterns", JsonOptions);
        Assert.Equal(3, byTitle!.TotalCount);

        // Set c2 to Damaged and c3 to Lost in DB, verify derived counts & that PUT /copies cannot bypass Status
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            (await db.Copies.SingleAsync(x => x.CopyId == c2.CopyId)).Status = DomainConstants.CopyStatuses.Damaged;
            (await db.Copies.SingleAsync(x => x.CopyId == c3.CopyId)).Status = DomainConstants.CopyStatuses.Lost;
            await db.SaveChangesAsync();
        }

        // Send an extra "status": "Available" property attempting to bypass workflow rules
        var bypassResp = await assistant.PutAsJsonAsync($"/api/v1/copies/{c2.CopyId}", new
        {
            barcode = "BC-HU-2002",
            notes = "Water damage",
            status = "Available"
        });
        Assert.Equal(HttpStatusCode.OK, bypassResp.StatusCode);
        var afterBypass = await bypassResp.Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions);
        Assert.Equal(DomainConstants.CopyStatuses.Damaged, afterBypass!.Status);
        Assert.Equal("BC-HU-2002", afterBypass.Barcode);

        // Derived counts on resource copies endpoint stay accurate even when filtered by status
        var resCopies = await assistant.GetFromJsonAsync<ResourceCopiesResponseDto>(
            $"/api/v1/resources/{resource.ResourceId}/copies?status=Damaged", JsonOptions);
        Assert.NotNull(resCopies);
        Assert.Equal(3, resCopies.TotalCopies);
        Assert.Equal(1, resCopies.AvailableCopies);
        Assert.Equal(1, resCopies.DamagedCopies);
        Assert.Equal(1, resCopies.LostCopies);
        Assert.Single(resCopies.Copies);
        Assert.Equal(c2.CopyId, resCopies.Copies[0].CopyId);

        // Public catalog reflects Available without leaking CopyId, Barcode, or ShelfLocation (BR-30, BR-34)
        var publicRaw = await anon.GetStringAsync($"/api/v1/catalog/{resource.ResourceId}");
        Assert.Contains("Available", publicRaw);
        Assert.DoesNotContain("SE-A-02", publicRaw);
        Assert.DoesNotContain("BC-HU-1001", publicRaw);
        Assert.DoesNotContain("BC-HU-2002", publicRaw);
        Assert.DoesNotContain("copyId", publicRaw, StringComparison.OrdinalIgnoreCase);

        // Archiving resource blocks registering new copies
        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsync($"/api/v1/resources/{resource.ResourceId}/archive", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/copies", new CreateCopyRequestDto())).StatusCode);
    }

    [Fact]
    public async Task PermanentDelete_IsManagerOnlyRequiresArchivedAndProtectsAllHistory()
    {
        using var assistant = CreateAuthClient(_assistantToken);
        using var manager = CreateAuthClient(_managerToken);

        // Create author + clean erroneous resource with 1 copy
        var author = (await (await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "Erroneous Author" }))
            .Content.ReadFromJsonAsync<AuthorResponseDto>(JsonOptions))!;
        var cleanRes = await CreateResourceAsync(assistant, "Erroneous Entry", "TEMP-1", [author.AuthorId]);
        var cleanCopy = (await (await assistant.PostAsJsonAsync($"/api/v1/resources/{cleanRes.ResourceId}/copies", new CreateCopyRequestDto { Barcode = "BC-ERR-1" }))
            .Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;

        // Assistant receives 403 Forbidden (BR-27)
        Assert.Equal(HttpStatusCode.Forbidden, (await assistant.DeleteAsync($"/api/v1/resources/{cleanRes.ResourceId}")).StatusCode);

        // Manager cannot delete while Active (BR-33)
        Assert.Equal(HttpStatusCode.Conflict, (await manager.DeleteAsync($"/api/v1/resources/{cleanRes.ResourceId}")).StatusCode);

        // Archive then Manager permanently deletes (204 No Content); copy & ResourceAuthors removed, Author preserved
        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsync($"/api/v1/resources/{cleanRes.ResourceId}/archive", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync($"/api/v1/resources/{cleanRes.ResourceId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await manager.DeleteAsync($"/api/v1/resources/{cleanRes.ResourceId}")).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            Assert.False(await db.Resources.AnyAsync(r => r.ResourceId == cleanRes.ResourceId));
            Assert.False(await db.Copies.AnyAsync(c => c.CopyId == cleanCopy.CopyId));
            Assert.True(await db.Authors.AnyAsync(a => a.AuthorId == author.AuthorId));
        }

        // Resource with CLOSED loan history cannot be deleted (BR-33)
        var loanRes = await CreateResourceAsync(assistant, "Historical Loan Book");
        var loanCopy = (await (await assistant.PostAsJsonAsync($"/api/v1/resources/{loanRes.ResourceId}/copies", new CreateCopyRequestDto()))
            .Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;
        // Resource with CANCELLED reservation history cannot be deleted (BR-33)
        var resvRes = await CreateResourceAsync(assistant, "Historical Reservation Book");
        // Resource with CopyResolution history cannot be deleted (BR-33 / FK RESTRICT)
        var resolutionRes = await CreateResourceAsync(assistant, "Historical Resolution Book");
        var resolutionCopy = (await (await assistant.PostAsJsonAsync($"/api/v1/resources/{resolutionRes.ResourceId}/copies", new CreateCopyRequestDto()))
            .Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var member = new Member
            {
                IdType = DomainConstants.IdTypes.University,
                IdNumber = "HU-HIST-001",
                FullName = "History Member",
                MemberCategoryId = _studentCategoryId,
                Email = "hist@haramaya.edu.et",
                Phone = "+251911009988",
                Status = DomainConstants.MemberStatuses.Active,
                RegisteredAt = DateTime.UtcNow
            };
            db.Members.Add(member);
            await db.SaveChangesAsync();

            var loan = new Loan { MemberId = member.MemberId, CheckedOutBy = _managerStaffId, CheckoutAt = DateTime.UtcNow };
            db.Loans.Add(loan);
            await db.SaveChangesAsync();

            db.LoanItems.Add(new LoanItem
            {
                LoanId = loan.LoanId,
                CopyId = loanCopy.CopyId,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14)),
                RenewalCount = 0,
                Status = DomainConstants.LoanItemStatuses.Closed,
                ReturnedAt = DateTime.UtcNow,
                ReturnCondition = DomainConstants.ReturnConditions.Good,
                OverdueDays = 0,
                ReturnedBy = _managerStaffId
            });

            db.Reservations.Add(new Reservation
            {
                ResourceId = resvRes.ResourceId,
                MemberId = member.MemberId,
                CreatedBy = _managerStaffId,
                CreatedAt = DateTime.UtcNow,
                Status = DomainConstants.ReservationStatuses.Cancelled,
                CancelReason = "No longer needed",
                ClosedAt = DateTime.UtcNow
            });

            var damagedCopy = await db.Copies.SingleAsync(c => c.CopyId == resolutionCopy.CopyId);
            damagedCopy.Status = DomainConstants.CopyStatuses.Archived;
            db.CopyResolutions.Add(new CopyResolution
            {
                CopyId = resolutionCopy.CopyId,
                CopyStatusBefore = DomainConstants.ResolutionStatusesBefore.Damaged,
                Decision = DomainConstants.ResolutionDecisions.WriteOff,
                Reason = "Irreparable water damage",
                ResolvedBy = _managerStaffId,
                ResolvedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }

        // Archive all three, then confirm permanent deletion is blocked for every single one
        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsync($"/api/v1/resources/{loanRes.ResourceId}/archive", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsync($"/api/v1/resources/{resvRes.ResourceId}/archive", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsync($"/api/v1/resources/{resolutionRes.ResourceId}/archive", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await manager.DeleteAsync($"/api/v1/resources/{loanRes.ResourceId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await manager.DeleteAsync($"/api/v1/resources/{resvRes.ResourceId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await manager.DeleteAsync($"/api/v1/resources/{resolutionRes.ResourceId}")).StatusCode);
    }

    [Fact]
    public async Task CopyResolution_EnforcesManagerDecisionsAndPreservesHistory()
    {
        using var assistant = CreateAuthClient(_assistantToken);
        using var manager = CreateAuthClient(_managerToken);
        using var anonymous = _factory.CreateClient();

        var resource = await CreateResourceAsync(assistant, "Resolution Test Resource");
        var damaged = (await (await assistant.PostAsJsonAsync(
                $"/api/v1/resources/{resource.ResourceId}/copies",
                new CreateCopyRequestDto { Barcode = "RES-DAMAGED" }))
            .Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;
        var lost = (await (await assistant.PostAsJsonAsync(
                $"/api/v1/resources/{resource.ResourceId}/copies",
                new CreateCopyRequestDto { Barcode = "RES-LOST" }))
            .Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;
        var writeOff = (await (await assistant.PostAsJsonAsync(
                $"/api/v1/resources/{resource.ResourceId}/copies",
                new CreateCopyRequestDto()))
            .Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;
        var concurrent = (await (await assistant.PostAsJsonAsync(
                $"/api/v1/resources/{resource.ResourceId}/copies",
                new CreateCopyRequestDto()))
            .Content.ReadFromJsonAsync<CopyResponseDto>(JsonOptions))!;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            (await db.Copies.SingleAsync(copy => copy.CopyId == damaged.CopyId)).Status =
                DomainConstants.CopyStatuses.Damaged;
            (await db.Copies.SingleAsync(copy => copy.CopyId == lost.CopyId)).Status =
                DomainConstants.CopyStatuses.Lost;
            (await db.Copies.SingleAsync(copy => copy.CopyId == writeOff.CopyId)).Status =
                DomainConstants.CopyStatuses.Damaged;
            (await db.Copies.SingleAsync(copy => copy.CopyId == concurrent.CopyId)).Status =
                DomainConstants.CopyStatuses.Damaged;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/v1/copy-resolutions/pending")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await assistant.GetAsync("/api/v1/copy-resolutions/pending")).StatusCode);

        var pending = await manager.GetFromJsonAsync<List<PendingCopyResolutionDto>>(
            "/api/v1/copy-resolutions/pending", JsonOptions);
        Assert.NotNull(pending);
        Assert.Contains(pending, copy => copy.CopyId == damaged.CopyId);
        Assert.Contains(pending, copy => copy.CopyId == lost.CopyId);
        Assert.Contains(pending, copy => copy.CopyId == writeOff.CopyId);

        var repairResponse = await manager.PostAsJsonAsync(
            $"/api/v1/copy-resolutions/copies/{damaged.CopyId}/repair",
            new CopyResolutionRequestDto { Reason = "Repaired binding" });
        Assert.Equal(HttpStatusCode.Created, repairResponse.StatusCode);

        var replaceResponse = await manager.PostAsJsonAsync(
            $"/api/v1/copy-resolutions/copies/{lost.CopyId}/replace",
            new ReplaceLostCopyRequestDto { Reason = "Replacement approved", Barcode = "RES-NEW" });
        Assert.Equal(HttpStatusCode.Created, replaceResponse.StatusCode);
        var replacementResult = await replaceResponse.Content.ReadFromJsonAsync<CopyResolutionResponseDto>(JsonOptions);
        Assert.NotNull(replacementResult);
        Assert.NotNull(replacementResult.ReplacementCopy);
        Assert.NotEqual(lost.CopyId, replacementResult.ReplacementCopy.CopyId);
        Assert.Equal(resource.ResourceId, replacementResult.ReplacementCopy.ResourceId);
        Assert.Equal(DomainConstants.CopyStatuses.Available, replacementResult.ReplacementCopy.Status);

        var writeOffResponse = await manager.PostAsJsonAsync(
            $"/api/v1/copy-resolutions/copies/{writeOff.CopyId}/write-off",
            new CopyResolutionRequestDto { Reason = "Beyond economical repair" });
        Assert.Equal(HttpStatusCode.Created, writeOffResponse.StatusCode);

        var invalidRepair = await manager.PostAsJsonAsync(
            $"/api/v1/copy-resolutions/copies/{lost.CopyId}/repair",
            new CopyResolutionRequestDto { Reason = "Wrong decision" });
        Assert.Equal(HttpStatusCode.Conflict, invalidRepair.StatusCode);

        var concurrentAttempts = await Task.WhenAll(
            manager.PostAsJsonAsync(
                $"/api/v1/copy-resolutions/copies/{concurrent.CopyId}/repair",
                new CopyResolutionRequestDto { Reason = "Concurrent repair A" }),
            manager.PostAsJsonAsync(
                $"/api/v1/copy-resolutions/copies/{concurrent.CopyId}/repair",
                new CopyResolutionRequestDto { Reason = "Concurrent repair B" }));
        Assert.Single(concurrentAttempts, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(concurrentAttempts, response => response.StatusCode == HttpStatusCode.Conflict);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            Assert.Equal(DomainConstants.CopyStatuses.Available,
                (await db.Copies.SingleAsync(copy => copy.CopyId == damaged.CopyId)).Status);
            Assert.Equal(DomainConstants.CopyStatuses.Archived,
                (await db.Copies.SingleAsync(copy => copy.CopyId == lost.CopyId)).Status);
            Assert.Equal(DomainConstants.CopyStatuses.Archived,
                (await db.Copies.SingleAsync(copy => copy.CopyId == writeOff.CopyId)).Status);
            Assert.Equal(DomainConstants.CopyStatuses.Available,
                (await db.Copies.SingleAsync(copy => copy.CopyId == concurrent.CopyId)).Status);

            var replacedResolution = await db.CopyResolutions.SingleAsync(
                resolution => resolution.CopyId == lost.CopyId);
            Assert.Equal(DomainConstants.CopyStatuses.Lost, replacedResolution.CopyStatusBefore);
            Assert.Equal(DomainConstants.ResolutionDecisions.Replace, replacedResolution.Decision);
            Assert.Equal("Replacement approved", replacedResolution.Reason);
            Assert.Equal(_managerStaffId, replacedResolution.ResolvedBy);
            Assert.Equal(replacementResult.ReplacementCopy!.CopyId, replacedResolution.ReplacementCopyId);

            var history = await manager.GetFromJsonAsync<List<CopyResolutionResponseDto>>(
                $"/api/v1/copy-resolutions/copies/{lost.CopyId}/history", JsonOptions);
            Assert.NotNull(history);
            Assert.Single(history);
            Assert.Equal("Replacement approved", history[0].Reason);
            Assert.Equal(_managerStaffId, history[0].ResolvedBy);
            Assert.NotNull(history[0].ReplacementCopy);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            (await db.StaffUsers.SingleAsync(staff => staff.StaffId == _managerStaffId)).AccountStatus =
                DomainConstants.AccountStatuses.Inactive;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await manager.GetAsync("/api/v1/copy-resolutions/pending")).StatusCode);
    }
}
