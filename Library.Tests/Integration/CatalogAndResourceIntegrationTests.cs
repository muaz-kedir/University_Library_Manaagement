using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Authors;
using Library.Application.DTOs.Public;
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
/// End-to-end PostgreSQL 16 integration tests for Public Catalog, Resources, Authors,
/// ResourceAuthors transactional ordering, archiving rules (BR-28), public data disclosure
/// protections (BR-29, BR-30, BR-34), and StaffOnly authorization per authoritative SRS.
/// </summary>
public sealed class CatalogAndResourceIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _dbName = $"ulms_cat_test_{Guid.NewGuid():N}";
    private string _adminConn = string.Empty;
    private string _dbConn = string.Empty;
    private ApiFoundationFactory _factory = null!;

    private const string ManagerUsername = "tadesse.mgr";
    private const string ManagerPassword = "Manager#2027";
    private const string AssistantUsername = "meron.asst";
    private const string AssistantPassword = "Assistant#2027";

    private int _managerStaffId;
    private string _managerToken = string.Empty;
    private string _assistantToken = string.Empty;
    private int _bookTypeId;
    private int _csSubjectId;
    private int _agriSubjectId;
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
            FullName = "Tadesse Bekele",
            Username = ManagerUsername,
            Email = "tadesse@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(ManagerPassword),
            RoleId = roles[DomainConstants.RoleNames.Manager],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        var assistant = new StaffUser
        {
            FullName = "Meron Girma",
            Username = AssistantUsername,
            Email = "meron@haramaya.edu.et",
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
        _agriSubjectId = await db.SubjectCategories.Where(sc => sc.SubjectName == "Agriculture").Select(sc => sc.SubjectCategoryId).SingleAsync();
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

    [Fact]
    public async Task AnonymousUsersCanBrowseCatalogButReceive401OnStaffRoutes()
    {
        using var anon = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/api/v1/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/api/v1/catalog/resource-types")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/api/v1/catalog/subject-categories")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync("/api/v1/catalog/99999")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/resources")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/resources/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/v1/resources", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/resources/1", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsync("/api/v1/resources/1/archive", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/resources/1/authors")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/authors")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/authors/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/v1/authors", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync("/api/v1/authors/1", new { })).StatusCode);
    }

    [Fact]
    public async Task Authors_CrudSearchAndNonUniqueNamesWorkAsSpecified()
    {
        using var assistant = CreateAuthClient(_assistantToken);

        var a1Resp = await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "  John Smith  " });
        Assert.Equal(HttpStatusCode.Created, a1Resp.StatusCode);
        var a1 = await a1Resp.Content.ReadFromJsonAsync<AuthorResponseDto>(JsonOptions);
        Assert.NotNull(a1);
        Assert.Equal("John Smith", a1.FullName);

        // Approved schema has NO unique constraint on Authors.FullName.
        var a2Resp = await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "John Smith" });
        Assert.Equal(HttpStatusCode.Created, a2Resp.StatusCode);
        var a2 = await a2Resp.Content.ReadFromJsonAsync<AuthorResponseDto>(JsonOptions);
        Assert.NotNull(a2);
        Assert.NotEqual(a1.AuthorId, a2.AuthorId);

        var updateResp = await assistant.PutAsJsonAsync($"/api/v1/authors/{a2.AuthorId}", new UpdateAuthorRequestDto { FullName = "Abebe Tsegaye" });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var search = await assistant.GetFromJsonAsync<PagedResult<AuthorResponseDto>>("/api/v1/authors?search=abebe", JsonOptions);
        Assert.NotNull(search);
        Assert.Single(search.Items);
        Assert.Equal("Abebe Tsegaye", search.Items[0].FullName);

        Assert.Equal(HttpStatusCode.NotFound, (await assistant.GetAsync("/api/v1/authors/99999")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "" })).StatusCode);
    }

    [Fact]
    public async Task ResourcesAndAuthors_EnforceLookupValidationOrderingAndAtomicRollback()
    {
        using var assistant = CreateAuthClient(_assistantToken);
        using var manager = CreateAuthClient(_managerToken);

        // Create authors
        var a1 = (await (await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "Thomas Cormen" }))
            .Content.ReadFromJsonAsync<AuthorResponseDto>(JsonOptions))!;
        var a2 = (await (await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "Charles Leiserson" }))
            .Content.ReadFromJsonAsync<AuthorResponseDto>(JsonOptions))!;
        var a3 = (await (await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "Ronald Rivest" }))
            .Content.ReadFromJsonAsync<AuthorResponseDto>(JsonOptions))!;

        // Nonexistent lookup references rejected with 400
        Assert.Equal(HttpStatusCode.BadRequest, (await assistant.PostAsJsonAsync("/api/v1/resources", new CreateResourceRequestDto
        {
            Title = "Bad Lookup",
            ResourceTypeId = 99999,
            SubjectCategoryId = _csSubjectId,
            PublicationYear = 2024
        })).StatusCode);

        // Create valid resource as Assistant (per authoritative SRS US-06)
        var createResp = await assistant.PostAsJsonAsync("/api/v1/resources", new CreateResourceRequestDto
        {
            Title = "Introduction to Algorithms",
            ResourceTypeId = _bookTypeId,
            SubjectCategoryId = _csSubjectId,
            PublicationYear = 2022,
            Publisher = "MIT Press",
            IsbnIssn = "978-0-262-04630-5",
            ShelfLocation = "CS-A-04",
            CoverImagePath = "/covers/clrs.jpg",
            AuthorIds = [a1.AuthorId, a2.AuthorId]
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var resource = await createResp.Content.ReadFromJsonAsync<ResourceDetailDto>(JsonOptions);
        Assert.NotNull(resource);
        Assert.Equal(0, resource.TotalCopies);
        Assert.Equal(0, resource.AvailableCopies);
        Assert.Equal(DomainConstants.ResourceStatuses.Active, resource.Status);
        Assert.Equal("CS-A-04", resource.ShelfLocation);
        Assert.Equal(new[] { a1.AuthorId, a2.AuthorId }, resource.Authors.Select(a => a.AuthorId).ToArray());
        Assert.Equal(new byte[] { 1, 2 }, resource.Authors.Select(a => a.AuthorOrder).ToArray());

        // Deactivate a separate resource type and verify:
        // (a) cannot be assigned on CREATE, (b) cannot be newly assigned on UPDATE,
        // (c) an existing resource keeping its deactivated type can still edit metadata.
        int journalTypeId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            journalTypeId = await db.ResourceTypes.Where(rt => rt.TypeName == "Journal").Select(rt => rt.ResourceTypeId).SingleAsync();
        }
        var legacyResource = (await (await assistant.PostAsJsonAsync("/api/v1/resources", new CreateResourceRequestDto
        {
            Title = "Legacy Journal",
            ResourceTypeId = journalTypeId,
            SubjectCategoryId = _agriSubjectId,
            PublicationYear = 2020
        })).Content.ReadFromJsonAsync<ResourceDetailDto>(JsonOptions))!;

        Assert.Equal(HttpStatusCode.OK, (await manager.PutAsync($"/api/v1/resource-types/{journalTypeId}/deactivate", null)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await assistant.PostAsJsonAsync("/api/v1/resources", new CreateResourceRequestDto
        {
            Title = "Blocked New Journal",
            ResourceTypeId = journalTypeId,
            SubjectCategoryId = _agriSubjectId,
            PublicationYear = 2024
        })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await assistant.PutAsJsonAsync($"/api/v1/resources/{resource.ResourceId}", new UpdateResourceRequestDto
        {
            Title = resource.Title,
            ResourceTypeId = journalTypeId,
            SubjectCategoryId = _csSubjectId,
            PublicationYear = resource.PublicationYear
        })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await assistant.PutAsJsonAsync($"/api/v1/resources/{legacyResource.ResourceId}", new UpdateResourceRequestDto
        {
            Title = "Legacy Journal (Updated)",
            ResourceTypeId = journalTypeId,
            SubjectCategoryId = _agriSubjectId,
            PublicationYear = 2020
        })).StatusCode);

        // ResourceAuthors: add, duplicate conflict, order conflict, reorder, rollback, remove+compact
        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/authors", new AddResourceAuthorRequestDto
        {
            AuthorId = a1.AuthorId
        })).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/authors", new AddResourceAuthorRequestDto
        {
            AuthorId = a3.AuthorId,
            AuthorOrder = 1
        })).StatusCode);

        var addResp = await assistant.PostAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/authors", new AddResourceAuthorRequestDto
        {
            AuthorId = a3.AuthorId
        });
        Assert.Equal(HttpStatusCode.OK, addResp.StatusCode);
        var added = await addResp.Content.ReadFromJsonAsync<List<ResourceAuthorItemDto>>(JsonOptions);
        Assert.NotNull(added);
        Assert.Equal(new byte[] { 1, 2, 3 }, added.Select(x => x.AuthorOrder).ToArray());

        // Atomic reorder succeeds without unique-index swap collisions
        var reorderResp = await assistant.PutAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/authors", new ReplaceResourceAuthorsRequestDto
        {
            AuthorIds = [a3.AuthorId, a1.AuthorId, a2.AuthorId]
        });
        Assert.Equal(HttpStatusCode.OK, reorderResp.StatusCode);
        var reordered = await reorderResp.Content.ReadFromJsonAsync<List<ResourceAuthorItemDto>>(JsonOptions);
        Assert.NotNull(reordered);
        Assert.Equal(new[] { a3.AuthorId, a1.AuthorId, a2.AuthorId }, reordered.Select(x => x.AuthorId).ToArray());
        Assert.Equal(new byte[] { 1, 2, 3 }, reordered.Select(x => x.AuthorOrder).ToArray());

        // Atomic rollback when an invalid AuthorId is included
        var badReplace = await assistant.PutAsJsonAsync($"/api/v1/resources/{resource.ResourceId}/authors", new ReplaceResourceAuthorsRequestDto
        {
            AuthorIds = [a2.AuthorId, 999999]
        });
        Assert.Equal(HttpStatusCode.BadRequest, badReplace.StatusCode);
        var afterFailedReplace = await assistant.GetFromJsonAsync<List<ResourceAuthorItemDto>>($"/api/v1/resources/{resource.ResourceId}/authors", JsonOptions);
        Assert.NotNull(afterFailedReplace);
        Assert.Equal(new[] { a3.AuthorId, a1.AuthorId, a2.AuthorId }, afterFailedReplace.Select(x => x.AuthorId).ToArray());

        // Remove middle author and confirm contiguous compaction (1..2)
        var removeResp = await assistant.DeleteAsync($"/api/v1/resources/{resource.ResourceId}/authors/{a1.AuthorId}");
        Assert.Equal(HttpStatusCode.OK, removeResp.StatusCode);
        var compacted = await removeResp.Content.ReadFromJsonAsync<List<ResourceAuthorItemDto>>(JsonOptions);
        Assert.NotNull(compacted);
        Assert.Equal(new[] { a3.AuthorId, a2.AuthorId }, compacted.Select(x => x.AuthorId).ToArray());
        Assert.Equal(new byte[] { 1, 2 }, compacted.Select(x => x.AuthorOrder).ToArray());

        // One author associated with multiple resources
        var linkOther = await assistant.PostAsJsonAsync($"/api/v1/resources/{legacyResource.ResourceId}/authors", new AddResourceAuthorRequestDto
        {
            AuthorId = a3.AuthorId
        });
        Assert.Equal(HttpStatusCode.OK, linkOther.StatusCode);
        var authorDetail = await assistant.GetFromJsonAsync<AuthorDetailResponseDto>($"/api/v1/authors/{a3.AuthorId}", JsonOptions);
        Assert.NotNull(authorDetail);
        Assert.Equal(2, authorDetail.Resources.Count);
    }

    [Fact]
    public async Task PublicCatalog_HidesPrivateFieldsAndArchivedResourcesAndEnforcesArchiveRules()
    {
        using var anon = _factory.CreateClient();
        using var assistant = CreateAuthClient(_assistantToken);

        var author = (await (await assistant.PostAsJsonAsync("/api/v1/authors", new CreateAuthorRequestDto { FullName = "Donald Knuth" }))
            .Content.ReadFromJsonAsync<AuthorResponseDto>(JsonOptions))!;

        var resource = (await (await assistant.PostAsJsonAsync("/api/v1/resources", new CreateResourceRequestDto
        {
            Title = "The Art of Computer Programming",
            ResourceTypeId = _bookTypeId,
            SubjectCategoryId = _csSubjectId,
            PublicationYear = 2011,
            Publisher = "Addison-Wesley",
            IsbnIssn = "978-0-321-75104-1",
            ShelfLocation = "SECRET-SHELF-Z9",
            CoverImagePath = "/covers/taocp.png",
            AuthorIds = [author.AuthorId]
        })).Content.ReadFromJsonAsync<ResourceDetailDto>(JsonOptions))!;

        // Initially 0 copies => Not available
        var list0 = await anon.GetFromJsonAsync<PagedResult<PublicCatalogItemDto>>("/api/v1/catalog?search=knuth", JsonOptions);
        Assert.NotNull(list0);
        Assert.Single(list0.Items);
        Assert.Equal("Not available", list0.Items[0].AvailabilityStatus);

        // Seed copies + open loan + waiting reservation directly in DB to verify BR-30, BR-34, BR-28
        int copyId;
        int loanItemId;
        int reservationId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var copy = new Copy
            {
                ResourceId = resource.ResourceId,
                Barcode = "BC-PRIVATE-777",
                Status = DomainConstants.CopyStatuses.Available,
                Notes = "Internal staff note",
                CreatedAt = DateTime.UtcNow
            };
            var member = new Member
            {
                IdType = DomainConstants.IdTypes.University,
                IdNumber = "HU-0001/26",
                FullName = "Private Member Name",
                MemberCategoryId = _studentCategoryId,
                Email = "private.member@haramaya.edu.et",
                Phone = "+251911223344",
                Status = DomainConstants.MemberStatuses.Active,
                RegisteredAt = DateTime.UtcNow
            };
            db.Copies.Add(copy);
            db.Members.Add(member);
            await db.SaveChangesAsync();
            copyId = copy.CopyId;

            var loan = new Loan
            {
                MemberId = member.MemberId,
                CheckedOutBy = _managerStaffId,
                CheckoutAt = DateTime.UtcNow
            };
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
            var reservation = new Reservation
            {
                ResourceId = resource.ResourceId,
                MemberId = member.MemberId,
                CreatedBy = _managerStaffId,
                CreatedAt = DateTime.UtcNow,
                Status = DomainConstants.ReservationStatuses.Waiting
            };
            db.LoanItems.Add(item);
            db.Reservations.Add(reservation);
            await db.SaveChangesAsync();
            loanItemId = item.LoanItemId;
            reservationId = reservation.ReservationId;
        }

        // Check raw public JSON never discloses any private/internal property or value (BR-30)
        var rawList = await anon.GetStringAsync($"/api/v1/catalog?search=art&resourceTypeId={_bookTypeId}&subjectCategoryId={_csSubjectId}");
        var rawDetail = await anon.GetStringAsync($"/api/v1/catalog/{resource.ResourceId}");

        foreach (var payload in new[] { rawList, rawDetail })
        {
            Assert.Contains("Available", payload);
            Assert.DoesNotContain("shelfLocation", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("SECRET-SHELF-Z9", payload);
            Assert.DoesNotContain("copyId", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("barcode", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("BC-PRIVATE-777", payload);
            Assert.DoesNotContain("totalCopies", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("availableCopies", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Private Member Name", payload);
            Assert.DoesNotContain("private.member@haramaya.edu.et", payload);
            Assert.DoesNotContain("Internal staff note", payload);
            Assert.DoesNotContain("archivedAt", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("createdAt", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("updatedAt", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("tadesse", payload, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("meron", payload, StringComparison.OrdinalIgnoreCase);
        }

        // Archiving blocked while open loan + Waiting reservation exist (BR-28)
        var blockedArchive = await assistant.PutAsync($"/api/v1/resources/{resource.ResourceId}/archive", null);
        Assert.Equal(HttpStatusCode.Conflict, blockedArchive.StatusCode);
        var blockedBody = await blockedArchive.Content.ReadAsStringAsync();
        Assert.Contains("1 active loan(s)", blockedBody);
        Assert.Contains("1 unresolved reservation(s)", blockedBody);

        // Close loan and cancel reservation, then archive succeeds
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var item = await db.LoanItems.SingleAsync(li => li.LoanItemId == loanItemId);
            item.Status = DomainConstants.LoanItemStatuses.Closed;
            item.ReturnedAt = DateTime.UtcNow;
            item.ReturnCondition = DomainConstants.ReturnConditions.Good;
            item.OverdueDays = 0;
            item.ReturnedBy = _managerStaffId;

            var res = await db.Reservations.SingleAsync(r => r.ReservationId == reservationId);
            res.Status = DomainConstants.ReservationStatuses.Cancelled;
            res.CancelReason = "Member cancelled";
            res.ClosedAt = DateTime.UtcNow;

            var copy = await db.Copies.SingleAsync(c => c.CopyId == copyId);
            copy.Status = DomainConstants.CopyStatuses.Archived;
            await db.SaveChangesAsync();
        }

        var archivedResp = await assistant.PutAsync($"/api/v1/resources/{resource.ResourceId}/archive", null);
        Assert.Equal(HttpStatusCode.OK, archivedResp.StatusCode);
        var archived = await archivedResp.Content.ReadFromJsonAsync<ResourceDetailDto>(JsonOptions);
        Assert.NotNull(archived);
        Assert.Equal(DomainConstants.ResourceStatuses.Archived, archived.Status);
        Assert.NotNull(archived.ArchivedAt);

        // Archived resource is hidden from public catalog (BR-29, US-05 AC4)
        var afterArchiveList = await anon.GetFromJsonAsync<PagedResult<PublicCatalogItemDto>>("/api/v1/catalog?search=knuth", JsonOptions);
        Assert.NotNull(afterArchiveList);
        Assert.Empty(afterArchiveList.Items);
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync($"/api/v1/catalog/{resource.ResourceId}")).StatusCode);

        // Staff can still retrieve archived resource
        Assert.Equal(HttpStatusCode.OK, (await assistant.GetAsync($"/api/v1/resources/{resource.ResourceId}")).StatusCode);
    }
}
