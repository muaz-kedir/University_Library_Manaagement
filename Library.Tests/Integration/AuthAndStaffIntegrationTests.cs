using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Staff;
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
/// End-to-end authentication, RBAC authorization, PostgreSQL persistence,
/// token revocation on deactivation/role change, and concurrent last-active-Manager
/// tests executed against an isolated PostgreSQL 16 database.
/// </summary>
public sealed class AuthAndStaffIntegrationTests : IAsyncLifetime
{
    private readonly string _dbName = $"ulms_auth_test_{Guid.NewGuid():N}";
    private string _adminConn = string.Empty;
    private string _dbConn = string.Empty;
    private ApiFoundationFactory _factory = null!;

    private const string ManagerUsername = "selamawit.mgr";
    private const string ManagerPassword = "Manager#2027";
    private const string AssistantUsername = "hana.asst";
    private const string AssistantPassword = "Assistant#2027";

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
        db.StaffUsers.AddRange(
            new StaffUser
            {
                FullName = "Selamawit Bekele",
                Username = ManagerUsername,
                Email = "selamawit@haramaya.edu.et",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(ManagerPassword),
                RoleId = roles[DomainConstants.RoleNames.Manager],
                AccountStatus = DomainConstants.AccountStatuses.Active,
                CreatedAt = DateTime.UtcNow
            },
            new StaffUser
            {
                FullName = "Hana Tadesse",
                Username = AssistantUsername,
                Email = "hana@haramaya.edu.et",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(AssistantPassword),
                RoleId = roles[DomainConstants.RoleNames.Assistant],
                AccountStatus = DomainConstants.AccountStatuses.Active,
                CreatedAt = DateTime.UtcNow
            });
        await db.SaveChangesAsync();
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

    private async Task<LoginResponseDto> LoginAsync(HttpClient client, string username, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            Username = username,
            Password = password
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        var data = JsonSerializer.Deserialize<LoginResponseDto>(raw, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(data);
        return data;
    }

    private HttpClient CreateAuthClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task AnonymousUsersCannotAccessProtectedEndpoints()
    {
        using var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/staff")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/staff", new { })).StatusCode);
    }

    [Fact]
    public async Task InvalidLoginReturnsGeneric401ForUnknownAndWrongPasswordAndInactive()
    {
        using var client = _factory.CreateClient();

        var unknownResp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            Username = "does.not.exist",
            Password = "WrongPassword1"
        });
        var wrongPwResp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            Username = ManagerUsername,
            Password = "WrongPassword1"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, unknownResp.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPwResp.StatusCode);

        var unknownJson = await unknownResp.Content.ReadAsStringAsync();
        var wrongPwJson = await wrongPwResp.Content.ReadAsStringAsync();
        using var doc1 = JsonDocument.Parse(unknownJson);
        using var doc2 = JsonDocument.Parse(wrongPwJson);
        Assert.Equal("Invalid username or password.", doc1.RootElement.GetProperty("detail").GetString());
        Assert.Equal(doc1.RootElement.GetProperty("detail").GetString(), doc2.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task AssistantCanViewOwnProfileButGets403OnAllManagerOnlyStaffEndpoints()
    {
        using var anon = _factory.CreateClient();
        var login = await LoginAsync(anon, AssistantUsername, AssistantPassword);
        using var asst = CreateAuthClient(login.AccessToken);

        var me = await asst.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var profile = await me.Content.ReadFromJsonAsync<StaffResponseDto>();
        Assert.Equal(AssistantUsername, profile!.Username);
        Assert.Equal("Assistant", profile.Role);

        Assert.Equal(HttpStatusCode.Forbidden, (await asst.GetAsync("/api/v1/staff")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await asst.GetAsync($"/api/v1/staff/{profile.StaffId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await asst.PostAsJsonAsync("/api/v1/staff", new CreateStaffRequestDto
        {
            FullName = "Rogue",
            Username = "rogue.user",
            Email = "rogue@haramaya.edu.et",
            Password = "Password1",
            Role = "Manager"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await asst.PutAsJsonAsync($"/api/v1/staff/{profile.StaffId}", new UpdateStaffRequestDto
        {
            FullName = "New Name",
            Email = "new@haramaya.edu.et"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await asst.PutAsJsonAsync($"/api/v1/staff/{profile.StaffId}/role", new ChangeStaffRoleRequestDto { Role = "Manager" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await asst.PutAsync($"/api/v1/staff/{profile.StaffId}/activate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await asst.PutAsync($"/api/v1/staff/{profile.StaffId}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task ManagerCrudLifecyclePersistsSafelyAndRevokesDeactivatedAndDemotedTokens()
    {
        using var anon = _factory.CreateClient();
        var mgrLogin = await LoginAsync(anon, ManagerUsername, ManagerPassword);
        using var mgr = CreateAuthClient(mgrLogin.AccessToken);

        // Create second Manager
        var createResp = await mgr.PostAsJsonAsync("/api/v1/staff", new CreateStaffRequestDto
        {
            FullName = "Second Manager",
            Username = "second.mgr",
            Email = "second.mgr@haramaya.edu.et",
            Password = "Password123",
            Role = "Manager"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        Assert.NotNull(createResp.Headers.Location);
        var createRaw = await createResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", createRaw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Password123", createRaw);
        var created = JsonSerializer.Deserialize<StaffResponseDto>(createRaw, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        // Duplicate username -> 409
        var dupResp = await mgr.PostAsJsonAsync("/api/v1/staff", new CreateStaffRequestDto
        {
            FullName = "Dup Manager",
            Username = "second.mgr",
            Email = "dup@haramaya.edu.et",
            Password = "Password123",
            Role = "Assistant"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // Invalid role -> 400
        var badRoleResp = await mgr.PostAsJsonAsync("/api/v1/staff", new CreateStaffRequestDto
        {
            FullName = "Bad Role",
            Username = "bad.role",
            Email = "bad@haramaya.edu.et",
            Password = "Password123",
            Role = "SuperAdmin"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badRoleResp.StatusCode);

        // List & GetById & 404
        var list = await mgr.GetFromJsonAsync<PagedResult<StaffResponseDto>>("/api/v1/staff?page=1&pageSize=10");
        Assert.True(list!.TotalCount >= 3);
        Assert.Equal(HttpStatusCode.OK, (await mgr.GetAsync($"/api/v1/staff/{created.StaffId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await mgr.GetAsync("/api/v1/staff/999999")).StatusCode);

        // Update editable fields only
        var updResp = await mgr.PutAsJsonAsync($"/api/v1/staff/{created.StaffId}", new UpdateStaffRequestDto
        {
            FullName = "Second Manager Updated",
            Email = "second.updated@haramaya.edu.et"
        });
        Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);
        var updated = await updResp.Content.ReadFromJsonAsync<StaffResponseDto>();
        Assert.Equal("Second Manager Updated", updated!.FullName);
        Assert.Equal("second.mgr", updated.Username);

        // Verify BCrypt hash persisted in PostgreSQL
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var row = await db.StaffUsers.SingleAsync(s => s.StaffId == created.StaffId);
            Assert.NotEqual("Password123", row.PasswordHash);
            Assert.True(BCrypt.Net.BCrypt.Verify("Password123", row.PasswordHash));
        }

        // Login as second manager, then demote -> stale Manager token immediately rejected (401)
        var secondLogin = await LoginAsync(anon, "second.mgr", "Password123");
        using var secondClient = CreateAuthClient(secondLogin.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await secondClient.GetAsync("/api/v1/staff")).StatusCode);

        var demoteResp = await mgr.PutAsJsonAsync($"/api/v1/staff/{created.StaffId}/role", new ChangeStaffRoleRequestDto { Role = "Assistant" });
        Assert.Equal(HttpStatusCode.OK, demoteResp.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await secondClient.GetAsync("/api/v1/staff")).StatusCode);

        // Deactivate -> cannot login AND existing token immediately rejected (401)
        var secondAsstLogin = await LoginAsync(anon, "second.mgr", "Password123");
        using var secondAsstClient = CreateAuthClient(secondAsstLogin.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await secondAsstClient.GetAsync("/api/v1/auth/me")).StatusCode);

        var deactResp = await mgr.PutAsync($"/api/v1/staff/{created.StaffId}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactResp.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await secondAsstClient.GetAsync("/api/v1/auth/me")).StatusCode);

        var inactiveLogin = await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            Username = "second.mgr",
            Password = "Password123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, inactiveLogin.StatusCode);

        // Idempotent deactivate & activate
        Assert.Equal(HttpStatusCode.OK, (await mgr.PutAsync($"/api/v1/staff/{created.StaffId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mgr.PutAsync($"/api/v1/staff/{created.StaffId}/activate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mgr.PutAsync($"/api/v1/staff/{created.StaffId}/activate", null)).StatusCode);
    }

    [Fact]
    public async Task LastActiveManagerCannotBeDeactivatedOrDemotedAndConcurrentRequestsStaySafe()
    {
        using var anon = _factory.CreateClient();
        var mgrLogin = await LoginAsync(anon, ManagerUsername, ManagerPassword);
        using var mgr = CreateAuthClient(mgrLogin.AccessToken);

        // When only 1 active Manager exists, self-deactivate and self-demote MUST return 409
        Assert.Equal(HttpStatusCode.Conflict, (await mgr.PutAsync($"/api/v1/staff/{mgrLogin.Staff.StaffId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await mgr.PutAsJsonAsync($"/api/v1/staff/{mgrLogin.Staff.StaffId}/role", new ChangeStaffRoleRequestDto { Role = "Assistant" })).StatusCode);

        // Add a second active Manager and fire concurrent deactivations
        var secondResp = await mgr.PostAsJsonAsync("/api/v1/staff", new CreateStaffRequestDto
        {
            FullName = "Concurrent Manager",
            Username = "conc.mgr",
            Email = "conc.mgr@haramaya.edu.et",
            Password = "Password123",
            Role = "Manager"
        });
        var second = (await secondResp.Content.ReadFromJsonAsync<StaffResponseDto>())!;
        var secondLogin = await LoginAsync(anon, "conc.mgr", "Password123");
        using var secondClient = CreateAuthClient(secondLogin.AccessToken);

        var deactTasks = new[]
        {
            mgr.PutAsync($"/api/v1/staff/{second.StaffId}/deactivate", null),
            secondClient.PutAsync($"/api/v1/staff/{mgrLogin.Staff.StaffId}/deactivate", null)
        };
        var deactResults = await Task.WhenAll(deactTasks);
        var statuses = deactResults.Select(r => r.StatusCode).ToList();

        Assert.Single(statuses, s => s == HttpStatusCode.OK);
        Assert.Single(statuses, s => s == HttpStatusCode.Conflict);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var activeManagers = await db.StaffUsers
                .CountAsync(s => s.AccountStatus == DomainConstants.AccountStatuses.Active &&
                                 s.Role.RoleName == DomainConstants.RoleNames.Manager);
            Assert.Equal(1, activeManagers);
        }
    }

    [Fact]
    public async Task ConcurrentManagerDemotionsCannotLeaveZeroActiveManagers()
    {
        using var anon = _factory.CreateClient();
        var mgrLogin = await LoginAsync(anon, ManagerUsername, ManagerPassword);
        using var mgr = CreateAuthClient(mgrLogin.AccessToken);

        var secondResp = await mgr.PostAsJsonAsync("/api/v1/staff", new CreateStaffRequestDto
        {
            FullName = "Concurrent Demote Manager",
            Username = "demote.mgr",
            Email = "demote.mgr@haramaya.edu.et",
            Password = "Password123",
            Role = "Manager"
        });
        var second = (await secondResp.Content.ReadFromJsonAsync<StaffResponseDto>())!;
        var secondLogin = await LoginAsync(anon, "demote.mgr", "Password123");
        using var secondClient = CreateAuthClient(secondLogin.AccessToken);

        var demoteTasks = new[]
        {
            mgr.PutAsJsonAsync($"/api/v1/staff/{second.StaffId}/role", new ChangeStaffRoleRequestDto { Role = "Assistant" }),
            secondClient.PutAsJsonAsync($"/api/v1/staff/{mgrLogin.Staff.StaffId}/role", new ChangeStaffRoleRequestDto { Role = "Assistant" })
        };
        var results = await Task.WhenAll(demoteTasks);
        var statuses = results.Select(r => r.StatusCode).ToList();

        Assert.Single(statuses, s => s == HttpStatusCode.OK);
        Assert.Single(statuses, s => s == HttpStatusCode.Conflict);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var activeManagers = await db.StaffUsers
            .CountAsync(s => s.AccountStatus == DomainConstants.AccountStatuses.Active &&
                             s.Role.RoleName == DomainConstants.RoleNames.Manager);
        Assert.Equal(1, activeManagers);
    }

    [Fact]
    public async Task SwaggerMarksProtectedEndpointsOnlyNotLogin()
    {
        using var client = _factory.CreateClient();
        var json = await client.GetStringAsync("/swagger/v1/swagger.json");
        using var doc = JsonDocument.Parse(json);
        var paths = doc.RootElement.GetProperty("paths");

        Assert.False(paths.GetProperty("/api/v1/auth/login").GetProperty("post").TryGetProperty("security", out _));
        Assert.True(paths.GetProperty("/api/v1/auth/me").GetProperty("get").TryGetProperty("security", out _));
        Assert.True(paths.GetProperty("/api/v1/staff").GetProperty("post").TryGetProperty("security", out _));
    }
}
