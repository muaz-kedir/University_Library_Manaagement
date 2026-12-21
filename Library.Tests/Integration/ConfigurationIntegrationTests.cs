using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Configuration;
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
/// End-to-end PostgreSQL 16 integration tests for Configuration and Lookup Data Management
/// (LibrarySettings, ResourceTypes, SubjectCategories, MemberCategories), covering
/// RBAC authorization, validation, uniqueness, FK protection, and idempotent seeding.
/// </summary>
public sealed class ConfigurationIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _dbName = $"ulms_cfg_test_{Guid.NewGuid():N}";
    private string _adminConn = string.Empty;
    private string _dbConn = string.Empty;
    private ApiFoundationFactory _factory = null!;

    private const string ManagerUsername = "abebe.mgr";
    private const string ManagerPassword = "Manager#2027";
    private const string AssistantUsername = "mekdes.asst";
    private const string AssistantPassword = "Assistant#2027";

    private int _managerStaffId;
    private string _managerToken = string.Empty;
    private string _assistantToken = string.Empty;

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
            FullName = "Abebe Kebede",
            Username = ManagerUsername,
            Email = "abebe@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(ManagerPassword),
            RoleId = roles[DomainConstants.RoleNames.Manager],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        var assistant = new StaffUser
        {
            FullName = "Mekdes Alemu",
            Username = AssistantUsername,
            Email = "mekdes@haramaya.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(AssistantPassword),
            RoleId = roles[DomainConstants.RoleNames.Assistant],
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };

        db.StaffUsers.AddRange(manager, assistant);
        await db.SaveChangesAsync();
        _managerStaffId = manager.StaffId;

        using var client = _factory.CreateClient();
        _managerToken = await LoginAndGetTokenAsync(client, ManagerUsername, ManagerPassword);
        _assistantToken = await LoginAndGetTokenAsync(client, AssistantUsername, AssistantPassword);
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

    private static async Task<string> LoginAndGetTokenAsync(HttpClient client, string username, string password)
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
    public async Task AnonymousUsersReceive401OnAllConfigurationEndpoints()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/api/v1/settings", new { collectionPeriodHours = 48 })).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/resource-types")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/resource-types/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/resource-types", new { typeName = "Map" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/api/v1/resource-types/1", new { typeName = "Book" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync("/api/v1/resource-types/1/activate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync("/api/v1/resource-types/1/deactivate", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/subject-categories")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/subject-categories/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/subject-categories", new { subjectName = "Law" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/api/v1/subject-categories/1", new { subjectName = "Law" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync("/api/v1/subject-categories/1/activate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync("/api/v1/subject-categories/1/deactivate", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/member-categories")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/member-categories/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/member-categories", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/api/v1/member-categories/1", new { })).StatusCode);
    }

    [Fact]
    public async Task LibrarySettings_EnforcesAuthorizationValidationAuditAndPersistence()
    {
        using var assistantClient = CreateAuthClient(_assistantToken);
        using var managerClient = CreateAuthClient(_managerToken);

        // Both roles can read settings
        var assistantGet = await assistantClient.GetAsync("/api/v1/settings");
        Assert.Equal(HttpStatusCode.OK, assistantGet.StatusCode);
        var initial = await assistantGet.Content.ReadFromJsonAsync<LibrarySettingsResponseDto>(JsonOptions);
        Assert.NotNull(initial);
        Assert.Equal(DomainConstants.SingletonSettingId, initial.SettingId);
        Assert.Equal(DomainConstants.DefaultCollectionPeriodHours, initial.CollectionPeriodHours);

        // Assistant cannot update settings
        var forbidden = await assistantClient.PutAsJsonAsync("/api/v1/settings", new UpdateLibrarySettingsRequestDto
        {
            CollectionPeriodHours = 48
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        // Invalid value rejected with 400
        var badReq = await managerClient.PutAsJsonAsync("/api/v1/settings", new UpdateLibrarySettingsRequestDto
        {
            CollectionPeriodHours = 0
        });
        Assert.Equal(HttpStatusCode.BadRequest, badReq.StatusCode);

        // Manager updates successfully
        var beforeUpdate = DateTime.UtcNow.AddSeconds(-1);
        var updateResp = await managerClient.PutAsJsonAsync("/api/v1/settings", new UpdateLibrarySettingsRequestDto
        {
            CollectionPeriodHours = 48
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await updateResp.Content.ReadFromJsonAsync<LibrarySettingsResponseDto>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal(1, updated.SettingId);
        Assert.Equal(48, updated.CollectionPeriodHours);
        Assert.Equal(_managerStaffId, updated.UpdatedBy);
        Assert.Equal("Abebe Kebede", updated.UpdatedByName);
        Assert.True(updated.UpdatedAt >= beforeUpdate);

        // Verify persisted in PostgreSQL as singleton row
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var rows = await db.LibrarySettings.AsNoTracking().ToListAsync();
        Assert.Single(rows);
        Assert.Equal(48, rows[0].CollectionPeriodHours);
        Assert.Equal(_managerStaffId, rows[0].UpdatedBy);

        // Missing singleton row returns 404 (restore in finally to keep DB clean)
        var originalRow = rows[0];
        try
        {
            db.LibrarySettings.Remove(new LibrarySettings { SettingId = DomainConstants.SingletonSettingId });
            await db.SaveChangesAsync();

            var missingGet = await managerClient.GetAsync("/api/v1/settings");
            Assert.Equal(HttpStatusCode.NotFound, missingGet.StatusCode);
        }
        finally
        {
            db.LibrarySettings.Add(new LibrarySettings
            {
                SettingId = DomainConstants.SingletonSettingId,
                CollectionPeriodHours = originalRow.CollectionPeriodHours,
                UpdatedBy = originalRow.UpdatedBy,
                UpdatedAt = originalRow.UpdatedAt
            });
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task ResourceTypes_FullLifecycleRbacUniquenessAndForeignKeyProtection()
    {
        using var assistantClient = CreateAuthClient(_assistantToken);
        using var managerClient = CreateAuthClient(_managerToken);

        // Assistant can list seeded types
        var listResp = await assistantClient.GetAsync("/api/v1/resource-types");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var seeded = await listResp.Content.ReadFromJsonAsync<List<ResourceTypeResponseDto>>(JsonOptions);
        Assert.NotNull(seeded);
        Assert.True(seeded.Count >= 4);

        // Assistant cannot write
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PostAsJsonAsync("/api/v1/resource-types", new CreateResourceTypeRequestDto { TypeName = "Atlas" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PutAsJsonAsync($"/api/v1/resource-types/{seeded[0].ResourceTypeId}", new UpdateResourceTypeRequestDto { TypeName = "Renamed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PutAsync($"/api/v1/resource-types/{seeded[0].ResourceTypeId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PutAsync($"/api/v1/resource-types/{seeded[0].ResourceTypeId}/activate", null)).StatusCode);

        // Not found
        Assert.Equal(HttpStatusCode.NotFound, (await managerClient.GetAsync("/api/v1/resource-types/99999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await managerClient.PutAsJsonAsync("/api/v1/resource-types/99999", new UpdateResourceTypeRequestDto { TypeName = "Ghost" })).StatusCode);

        // Create valid type
        var createResp = await managerClient.PostAsJsonAsync("/api/v1/resource-types", new CreateResourceTypeRequestDto { TypeName = "  Atlas  " });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<ResourceTypeResponseDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Atlas", created.TypeName);
        Assert.True(created.IsActive);

        // Case-insensitive duplicate rejected with 409
        var dupResp = await managerClient.PostAsJsonAsync("/api/v1/resource-types", new CreateResourceTypeRequestDto { TypeName = "atlas" });
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // Self-rename with case change succeeds
        var selfUpdate = await managerClient.PutAsJsonAsync($"/api/v1/resource-types/{created.ResourceTypeId}", new UpdateResourceTypeRequestDto { TypeName = "Map Atlas" });
        Assert.Equal(HttpStatusCode.OK, selfUpdate.StatusCode);

        // Rename colliding with existing seeded type fails with 409
        var clash = await managerClient.PutAsJsonAsync($"/api/v1/resource-types/{created.ResourceTypeId}", new UpdateResourceTypeRequestDto { TypeName = "book" });
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);

        // Attach a Resource referencing this ResourceType to verify non-destructive deactivation and FK RESTRICT
        int resourceId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var subjectId = await db.SubjectCategories.Select(sc => sc.SubjectCategoryId).FirstAsync();
            var resource = new Resource
            {
                Title = "Ethiopian Historical Atlas",
                ResourceTypeId = created.ResourceTypeId,
                SubjectCategoryId = subjectId,
                PublicationYear = 2024,
                Status = DomainConstants.ResourceStatuses.Active,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.Resources.Add(resource);
            await db.SaveChangesAsync();
            resourceId = resource.ResourceId;
        }

        // Deactivate (idempotent) preserves existing Resource relationship
        var deact1 = await managerClient.PutAsync($"/api/v1/resource-types/{created.ResourceTypeId}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deact1.StatusCode);
        var deactDto = await deact1.Content.ReadFromJsonAsync<ResourceTypeResponseDto>(JsonOptions);
        Assert.NotNull(deactDto);
        Assert.False(deactDto.IsActive);

        Assert.Equal(HttpStatusCode.OK, (await managerClient.PutAsync($"/api/v1/resource-types/{created.ResourceTypeId}/deactivate", null)).StatusCode);

        // activeOnly filter excludes deactivated type
        var activeList = await assistantClient.GetFromJsonAsync<List<ResourceTypeResponseDto>>("/api/v1/resource-types?activeOnly=true", JsonOptions);
        Assert.NotNull(activeList);
        Assert.DoesNotContain(activeList, rt => rt.ResourceTypeId == created.ResourceTypeId);

        var inactiveList = await assistantClient.GetFromJsonAsync<List<ResourceTypeResponseDto>>("/api/v1/resource-types?activeOnly=false", JsonOptions);
        Assert.NotNull(inactiveList);
        Assert.Contains(inactiveList, rt => rt.ResourceTypeId == created.ResourceTypeId);

        // Direct DB delete blocked by FK_Resources_ResourceTypes (23503)
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var existingResource = await db.Resources.AsNoTracking().FirstAsync(r => r.ResourceId == resourceId);
            Assert.Equal(created.ResourceTypeId, existingResource.ResourceTypeId);

            db.ResourceTypes.Remove(new ResourceType { ResourceTypeId = created.ResourceTypeId });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var pg = Assert.IsType<PostgresException>(ex.InnerException);
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
        }

        // Reactivate (idempotent)
        var act = await managerClient.PutAsync($"/api/v1/resource-types/{created.ResourceTypeId}/activate", null);
        Assert.Equal(HttpStatusCode.OK, act.StatusCode);
        var actDto = await act.Content.ReadFromJsonAsync<ResourceTypeResponseDto>(JsonOptions);
        Assert.NotNull(actDto);
        Assert.True(actDto.IsActive);
        Assert.Equal(HttpStatusCode.OK, (await managerClient.PutAsync($"/api/v1/resource-types/{created.ResourceTypeId}/activate", null)).StatusCode);
    }

    [Fact]
    public async Task SubjectCategories_FullLifecycleRbacUniquenessAndForeignKeyProtection()
    {
        using var assistantClient = CreateAuthClient(_assistantToken);
        using var managerClient = CreateAuthClient(_managerToken);

        var seeded = await assistantClient.GetFromJsonAsync<List<SubjectCategoryResponseDto>>("/api/v1/subject-categories", JsonOptions);
        Assert.NotNull(seeded);
        Assert.True(seeded.Count >= 8);

        // Assistant cannot write
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PostAsJsonAsync("/api/v1/subject-categories", new CreateSubjectCategoryRequestDto { SubjectName = "Law" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PutAsJsonAsync($"/api/v1/subject-categories/{seeded[0].SubjectCategoryId}", new UpdateSubjectCategoryRequestDto { SubjectName = "Renamed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PutAsync($"/api/v1/subject-categories/{seeded[0].SubjectCategoryId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PutAsync($"/api/v1/subject-categories/{seeded[0].SubjectCategoryId}/activate", null)).StatusCode);

        // Not found
        Assert.Equal(HttpStatusCode.NotFound, (await managerClient.GetAsync("/api/v1/subject-categories/99999")).StatusCode);

        // Create, duplicate check, update
        var createResp = await managerClient.PostAsJsonAsync("/api/v1/subject-categories", new CreateSubjectCategoryRequestDto { SubjectName = "Law" });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<SubjectCategoryResponseDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Law", created.SubjectName);
        Assert.True(created.IsActive);

        Assert.Equal(HttpStatusCode.Conflict, (await managerClient.PostAsJsonAsync("/api/v1/subject-categories", new CreateSubjectCategoryRequestDto { SubjectName = "law" })).StatusCode);

        var updateResp = await managerClient.PutAsJsonAsync($"/api/v1/subject-categories/{created.SubjectCategoryId}", new UpdateSubjectCategoryRequestDto { SubjectName = "Public Law" });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await managerClient.PutAsJsonAsync($"/api/v1/subject-categories/{created.SubjectCategoryId}", new UpdateSubjectCategoryRequestDto { SubjectName = "agriculture" })).StatusCode);

        // Attach a Resource to verify FK RESTRICT and non-destructive deactivation
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var typeId = await db.ResourceTypes.Select(rt => rt.ResourceTypeId).FirstAsync();
            db.Resources.Add(new Resource
            {
                Title = "Constitutional Law of Ethiopia",
                ResourceTypeId = typeId,
                SubjectCategoryId = created.SubjectCategoryId,
                PublicationYear = 2023,
                Status = DomainConstants.ResourceStatuses.Active,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.OK, (await managerClient.PutAsync($"/api/v1/subject-categories/{created.SubjectCategoryId}/deactivate", null)).StatusCode);

        var activeOnly = await assistantClient.GetFromJsonAsync<List<SubjectCategoryResponseDto>>("/api/v1/subject-categories?activeOnly=true", JsonOptions);
        Assert.NotNull(activeOnly);
        Assert.DoesNotContain(activeOnly, sc => sc.SubjectCategoryId == created.SubjectCategoryId);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            db.SubjectCategories.Remove(new SubjectCategory { SubjectCategoryId = created.SubjectCategoryId });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var pg = Assert.IsType<PostgresException>(ex.InnerException);
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
        }

        Assert.Equal(HttpStatusCode.OK, (await managerClient.PutAsync($"/api/v1/subject-categories/{created.SubjectCategoryId}/activate", null)).StatusCode);
    }

    [Fact]
    public async Task MemberCategories_FullLifecycleValidationRbacAndRelationshipProtection()
    {
        using var assistantClient = CreateAuthClient(_assistantToken);
        using var managerClient = CreateAuthClient(_managerToken);

        var seeded = await assistantClient.GetFromJsonAsync<List<MemberCategoryResponseDto>>("/api/v1/member-categories", JsonOptions);
        Assert.NotNull(seeded);
        Assert.True(seeded.Count >= 6);

        // Assistant cannot create or update
        var createPayload = new CreateMemberCategoryRequestDto
        {
            CategoryName = "Postgraduates",
            IdType = DomainConstants.IdTypes.University,
            MaxLoans = 6,
            LoanDurationDays = 21,
            MaxRenewals = 2,
            RenewalAllowed = true
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PostAsJsonAsync("/api/v1/member-categories", createPayload)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await assistantClient.PutAsJsonAsync($"/api/v1/member-categories/{seeded[0].MemberCategoryId}", new UpdateMemberCategoryRequestDto
        {
            CategoryName = seeded[0].CategoryName,
            IdType = seeded[0].IdType,
            MaxLoans = 10,
            LoanDurationDays = 30,
            MaxRenewals = 2,
            RenewalAllowed = true
        })).StatusCode);

        // Invalid limits return 400
        Assert.Equal(HttpStatusCode.BadRequest, (await managerClient.PostAsJsonAsync("/api/v1/member-categories", createPayload with { MaxLoans = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await managerClient.PostAsJsonAsync("/api/v1/member-categories", createPayload with { LoanDurationDays = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await managerClient.PostAsJsonAsync("/api/v1/member-categories", createPayload with { MaxRenewals = -1 })).StatusCode);

        // Approved schema/SRS allow RenewalAllowed and MaxRenewals independently (BR-04, BR-14, BR-36)
        var pausedResp = await managerClient.PostAsJsonAsync("/api/v1/member-categories", createPayload with
        {
            CategoryName = "Paused Renewal Category",
            RenewalAllowed = false,
            MaxRenewals = 2
        });
        Assert.Equal(HttpStatusCode.Created, pausedResp.StatusCode);
        var paused = await pausedResp.Content.ReadFromJsonAsync<MemberCategoryResponseDto>(JsonOptions);
        Assert.NotNull(paused);
        Assert.False(paused.RenewalAllowed);
        Assert.Equal(2, paused.MaxRenewals);

        var zeroLimitResp = await managerClient.PutAsJsonAsync($"/api/v1/member-categories/{paused.MemberCategoryId}", new UpdateMemberCategoryRequestDto
        {
            CategoryName = paused.CategoryName,
            IdType = paused.IdType,
            MaxLoans = paused.MaxLoans,
            LoanDurationDays = paused.LoanDurationDays,
            MaxRenewals = 0,
            RenewalAllowed = true
        });
        Assert.Equal(HttpStatusCode.OK, zeroLimitResp.StatusCode);
        var zeroLimit = await zeroLimitResp.Content.ReadFromJsonAsync<MemberCategoryResponseDto>(JsonOptions);
        Assert.NotNull(zeroLimit);
        Assert.True(zeroLimit.RenewalAllowed);
        Assert.Equal(0, zeroLimit.MaxRenewals);

        // Valid create
        var createResp = await managerClient.PostAsJsonAsync("/api/v1/member-categories", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<MemberCategoryResponseDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Postgraduates", created.CategoryName);

        // Case-insensitive duplicate rejected with 409
        Assert.Equal(HttpStatusCode.Conflict, (await managerClient.PostAsJsonAsync("/api/v1/member-categories", createPayload with { CategoryName = "postgraduates" })).StatusCode);

        // Not found
        Assert.Equal(HttpStatusCode.NotFound, (await managerClient.GetAsync("/api/v1/member-categories/99999")).StatusCode);

        // Changing IdType when NO members belong to the category succeeds
        var changeIdTypeNoMembers = await managerClient.PutAsJsonAsync($"/api/v1/member-categories/{created.MemberCategoryId}", new UpdateMemberCategoryRequestDto
        {
            CategoryName = "Visiting Postgraduates",
            IdType = DomainConstants.IdTypes.National,
            MaxLoans = 5,
            LoanDurationDays = 21,
            MaxRenewals = 1,
            RenewalAllowed = true
        });
        Assert.Equal(HttpStatusCode.OK, changeIdTypeNoMembers.StatusCode);

        // Register a member under this category
        int memberId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var member = new Member
            {
                IdType = DomainConstants.IdTypes.National,
                IdNumber = "ET-NAT-0001",
                FullName = "Dawit Girma",
                MemberCategoryId = created.MemberCategoryId,
                Email = "dawit@example.com",
                Phone = "+251911000001",
                Status = DomainConstants.MemberStatuses.Active,
                RegisteredAt = DateTime.UtcNow
            };
            db.Members.Add(member);
            await db.SaveChangesAsync();
            memberId = member.MemberId;
        }

        // Changing IdType is blocked once members exist (409 Conflict)
        var blockedIdTypeChange = await managerClient.PutAsJsonAsync($"/api/v1/member-categories/{created.MemberCategoryId}", new UpdateMemberCategoryRequestDto
        {
            CategoryName = "Visiting Postgraduates",
            IdType = DomainConstants.IdTypes.University,
            MaxLoans = 5,
            LoanDurationDays = 21,
            MaxRenewals = 1,
            RenewalAllowed = true
        });
        Assert.Equal(HttpStatusCode.Conflict, blockedIdTypeChange.StatusCode);

        // Updating borrowing policy while keeping IdType succeeds and preserves Member link
        var policyUpdate = await managerClient.PutAsJsonAsync($"/api/v1/member-categories/{created.MemberCategoryId}", new UpdateMemberCategoryRequestDto
        {
            CategoryName = "Visiting Postgraduates",
            IdType = DomainConstants.IdTypes.National,
            MaxLoans = 7,
            LoanDurationDays = 28,
            MaxRenewals = 2,
            RenewalAllowed = true
        });
        Assert.Equal(HttpStatusCode.OK, policyUpdate.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var member = await db.Members.AsNoTracking().FirstAsync(m => m.MemberId == memberId);
            Assert.Equal(created.MemberCategoryId, member.MemberCategoryId);
            Assert.Equal(DomainConstants.IdTypes.National, member.IdType);

            // Direct DB delete blocked by FK_Members_MemberCategories (23503)
            db.MemberCategories.Remove(new MemberCategory { MemberCategoryId = created.MemberCategoryId });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var pg = Assert.IsType<PostgresException>(ex.InnerException);
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
        }
    }

    [Fact]
    public async Task Seeder_IsIdempotentAndDoesNotOverwriteCustomizedConfiguration()
    {
        using var managerClient = CreateAuthClient(_managerToken);

        var settingsResp = await managerClient.PutAsJsonAsync("/api/v1/settings", new UpdateLibrarySettingsRequestDto
        {
            CollectionPeriodHours = 72
        });
        Assert.Equal(HttpStatusCode.OK, settingsResp.StatusCode);

        var categories = await managerClient.GetFromJsonAsync<List<MemberCategoryResponseDto>>("/api/v1/member-categories", JsonOptions);
        Assert.NotNull(categories);
        var students = categories.First(c => c.CategoryName == "Students");
        var catResp = await managerClient.PutAsJsonAsync($"/api/v1/member-categories/{students.MemberCategoryId}", new UpdateMemberCategoryRequestDto
        {
            CategoryName = students.CategoryName,
            IdType = students.IdType,
            MaxLoans = 6,
            LoanDurationDays = 21,
            MaxRenewals = 2,
            RenewalAllowed = true
        });
        Assert.Equal(HttpStatusCode.OK, catResp.StatusCode);

        // Re-run seeder
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var beforeTypes = await db.ResourceTypes.CountAsync();
        var beforeSubjects = await db.SubjectCategories.CountAsync();
        var beforeMemberCats = await db.MemberCategories.CountAsync();

        await DatabaseSeeder.SeedAsync(db);

        Assert.Equal(beforeTypes, await db.ResourceTypes.CountAsync());
        Assert.Equal(beforeSubjects, await db.SubjectCategories.CountAsync());
        Assert.Equal(beforeMemberCats, await db.MemberCategories.CountAsync());
        Assert.Equal(1, await db.LibrarySettings.CountAsync());

        var settings = await db.LibrarySettings.AsNoTracking().SingleAsync();
        Assert.Equal(72, settings.CollectionPeriodHours);

        var refreshedStudents = await db.MemberCategories.AsNoTracking().SingleAsync(mc => mc.MemberCategoryId == students.MemberCategoryId);
        Assert.Equal(6, refreshedStudents.MaxLoans);
        Assert.Equal(21, refreshedStudents.LoanDurationDays);
        Assert.Equal(2, refreshedStudents.MaxRenewals);
    }
}
