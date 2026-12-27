using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Reservations;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Data.Seed;
using Library.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Library.Tests.Integration;

public sealed class ReservationManagementIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestFixture _database = new();
    private readonly TestClock _clock = new();
    private ApiFoundationFactory _root = null!;
    private WebApplicationFactory<Program> _host = null!;
    private string _token = string.Empty;
    private int _staff, _member, _inactive, _other, _resource;

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow { get; set; } = new(2028, 12, 18, 8, 0, 0, DateTimeKind.Utc);
        public TimeZoneInfo LibraryTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test EAT", TimeSpan.FromHours(3), "EAT", "EAT");
        public DateOnly LibraryToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, LibraryTimeZone));
    }

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        _root = new ApiFoundationFactory("Development", new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = _database.ConnectionString });
        _host = _root.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        { services.RemoveAll<IClock>(); services.AddSingleton<IClock>(_clock); }));
        await using var db = _database.CreateDbContext();
        await DatabaseSeeder.SeedAsync(db);
        var roleId = await db.Roles.Where(x => x.RoleName == "Assistant").Select(x => x.RoleId).SingleAsync();
        var staff = new StaffUser { FullName = "Reservation Assistant", Username = "reservation.asst", Email = "reservation@test.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Reservation#Test123"), RoleId = roleId };
        var category = await db.MemberCategories.FirstAsync();
        var member = new Member { FullName = "Reservation Member", IdType = category.IdType, IdNumber = "RES-1",
            Email = "res1@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var inactive = new Member { FullName = "Inactive Member", IdType = category.IdType, IdNumber = "RES-2",
            Email = "res2@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId, Status = "Inactive" };
        var other = new Member { FullName = "Other Reservation Member", IdType = category.IdType, IdNumber = "RES-3",
            Email = "res3@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var resource = new Resource { Title = "Reservation Resource", ResourceTypeId = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync(),
            SubjectCategoryId = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync(), PublicationYear = 2020 };
        db.AddRange(staff, member, inactive, other, resource);
        await db.SaveChangesAsync();
        (_staff, _member, _inactive, _other, _resource) = (staff.StaffId, member.MemberId, inactive.MemberId, other.MemberId, resource.ResourceId);
        using var client = _host.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto { Username = staff.Username, Password = "Reservation#Test123" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _token = (await response.Content.ReadFromJsonAsync<LoginResponseDto>())!.AccessToken;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null) await _host.DisposeAsync();
        if (_root is not null) await _root.DisposeAsync();
        await _database.DisposeAsync();
    }

    private HttpClient Client(bool authenticated = true)
    {
        var client = _host.CreateClient();
        if (authenticated) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return client;
    }

    private async Task<int> AddWaiting(int memberId, DateTime created)
    {
        await using var db = _database.CreateDbContext();
        var row = new Reservation { ResourceId = _resource, MemberId = memberId, CreatedBy = _staff, CreatedAt = created, Status = "Waiting" };
        db.Reservations.Add(row); await db.SaveChangesAsync(); return row.ReservationId;
    }

    [Fact]
    public async Task CreatePersistsWaitingAndDuplicateIsRejectedByServiceAndConstraint()
    {
        using var client = Client();
        var body = new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource };
        using var first = await client.PostAsJsonAsync("/api/v1/reservations", body);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var duplicate = await client.PostAsJsonAsync("/api/v1/reservations", body);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await using var db = _database.CreateDbContext();
        Assert.Equal("Waiting", (await db.Reservations.SingleAsync()).Status);
        Assert.Equal(_staff, (await db.Reservations.SingleAsync()).CreatedBy);
    }

    [Fact]
    public async Task CreateRejectsInactiveMemberAndUnauthorizedCaller()
    {
        using var client = Client();
        using var inactive = await client.PostAsJsonAsync("/api/v1/reservations", new CreateReservationRequestDto { MemberId = _inactive, ResourceId = _resource });
        Assert.Equal(HttpStatusCode.Conflict, inactive.StatusCode);
        using var anonymous = Client(false);
        using var unauthorized = await anonymous.PostAsJsonAsync("/api/v1/reservations", new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource });
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    [Fact]
    public async Task CreateRejectsResourceWithAvailableCopy()
    {
        await using (var db = _database.CreateDbContext())
        { db.Copies.Add(new Copy { ResourceId = _resource, Status = "Available" }); await db.SaveChangesAsync(); }
        using var client = Client();
        using var response = await client.PostAsJsonAsync("/api/v1/reservations", new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await using var verify = _database.CreateDbContext();
        Assert.Empty(await verify.Reservations.ToListAsync());
    }

    [Fact]
    public async Task ConcurrentDuplicateRequestsCreateOneActiveReservation()
    {
        using var firstClient = Client(); using var secondClient = Client();
        var body = new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource };
        var responses = await Task.WhenAll(firstClient.PostAsJsonAsync("/api/v1/reservations", body), secondClient.PostAsJsonAsync("/api/v1/reservations", body));
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in responses) response.Dispose();
        await using var db = _database.CreateDbContext();
        Assert.Single(await db.Reservations.Where(x => x.Status == "Waiting").ToListAsync());
    }

    [Fact]
    public async Task CancellationClosesWaitingReservationWithReason()
    {
        using var client = Client();
        using var created = await client.PostAsJsonAsync("/api/v1/reservations", new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource });
        var result = await created.Content.ReadFromJsonAsync<ReservationDto>();
        using var cancelled = await client.PutAsJsonAsync($"/api/v1/reservations/{result!.ReservationId}/cancel", new CancelReservationRequestDto { Reason = "Member withdrew" });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        await using var db = _database.CreateDbContext();
        var row = await db.Reservations.SingleAsync();
        Assert.Equal("Cancelled", row.Status); Assert.Equal("Member withdrew", row.CancelReason); Assert.NotNull(row.ClosedAt);
    }

    [Fact]
    public async Task ExpiryAllocatesOldestActiveWaitingMemberAndPersistsNotifications()
    {
        var winner = await AddWaiting(_other, _clock.UtcNow.AddMinutes(-3));
        var later = await AddWaiting(_member, _clock.UtcNow.AddMinutes(-1));
        var skipped = await AddWaiting(_inactive, _clock.UtcNow.AddMinutes(-2));
        var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
        await using (var db = _database.CreateDbContext())
        {
            var expired = new Reservation { ResourceId = _resource, MemberId = _inactive, CreatedBy = _staff, CreatedAt = _clock.UtcNow.AddDays(-1),
                Status = "Allocated", AllocatedCopy = copy, AllocatedAt = _clock.UtcNow.AddHours(-26), CollectionDeadline = _clock.UtcNow.AddHours(-2) };
            db.Add(expired); await db.SaveChangesAsync();
        }
        using var scope = _host.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IReservationService>().ExpireDueAsync();
        await using var verify = _database.CreateDbContext();
        Assert.Equal("Expired", (await verify.Reservations.SingleAsync(x => x.ReservationId != winner && x.ReservationId != later && x.ReservationId != skipped)).Status);
        var allocated = await verify.Reservations.SingleAsync(x => x.ReservationId == winner);
        Assert.Equal("Waiting", (await verify.Reservations.FindAsync(later))!.Status);
        Assert.Equal("Waiting", (await verify.Reservations.FindAsync(skipped))!.Status);
        Assert.Equal("Allocated", allocated.Status); Assert.Equal(copy.CopyId, allocated.AllocatedCopyId);
        Assert.Contains(await verify.EmailNotifications.ToListAsync(), x => x.ReservationId == winner && x.Type == "HoldAvailable");
        Assert.Contains(await verify.EmailNotifications.ToListAsync(), x => x.Type == "HoldExpired");
    }

    [Fact]
    public async Task CollectionCreatesLoanAndTransitionsReservedCopyAtomically()
    {
        int id, copyId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var row = new Reservation { ResourceId = _resource, MemberId = _member, CreatedBy = _staff, CreatedAt = _clock.UtcNow.AddHours(-1),
                Status = "Allocated", AllocatedCopy = copy, AllocatedAt = _clock.UtcNow.AddHours(-1), CollectionDeadline = _clock.UtcNow.AddHours(5) };
            db.Add(row); await db.SaveChangesAsync(); id = row.ReservationId; copyId = copy.CopyId;
        }
        using var client = Client();
        using var response = await client.PostAsync($"/api/v1/reservations/{id}/collect", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var verify = _database.CreateDbContext();
        var rowAfter = await verify.Reservations.SingleAsync(x => x.ReservationId == id);
        Assert.Equal("Collected", rowAfter.Status); Assert.NotNull(rowAfter.LoanItemId);
        Assert.Equal("Borrowed", (await verify.Copies.SingleAsync(x => x.CopyId == copyId)).Status);
        Assert.Single(await verify.LoanItems.Where(x => x.CopyId == copyId).ToListAsync());
    }

    [Fact]
    public async Task CollectionDatabaseFailureRollsBackReservationAndCopyChanges()
    {
        int id, copyId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var row = new Reservation { ResourceId = _resource, MemberId = _member, CreatedBy = _staff, CreatedAt = _clock.UtcNow.AddHours(-1),
                Status = "Allocated", AllocatedCopy = copy, AllocatedAt = _clock.UtcNow.AddHours(-1), CollectionDeadline = _clock.UtcNow.AddHours(5) };
            db.Add(row); await db.SaveChangesAsync(); id = row.ReservationId; copyId = copy.CopyId;
        }
        using var scope = _host.Services.CreateScope();
        await Assert.ThrowsAsync<DbUpdateException>(() => scope.ServiceProvider.GetRequiredService<ILoanService>()
            .CollectReservationAsync(id, int.MaxValue));
        await using var verify = _database.CreateDbContext();
        Assert.Equal("Allocated", (await verify.Reservations.SingleAsync(x => x.ReservationId == id)).Status);
        Assert.Equal("Reserved", (await verify.Copies.SingleAsync(x => x.CopyId == copyId)).Status);
        Assert.Empty(await verify.LoanItems.ToListAsync());
    }
}
