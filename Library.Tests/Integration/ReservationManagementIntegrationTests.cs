using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Library.Application.Common;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Reservations;
using Library.Application.DTOs.Returns;
using Library.Application.Interfaces;
using Library.Domain.Entities;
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
    private int _staff, _member, _inactive, _other, _third, _resource;

    private sealed class TestClock : IClock
    {
        // Keep test clock aligned with real UTC wall-clock so JWT nbf/exp checks succeed.
        public DateTime UtcNow { get; set; } = DateTime.UtcNow;
        public TimeZoneInfo LibraryTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test EAT", TimeSpan.FromHours(3), "EAT", "EAT");
        public DateOnly LibraryToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, LibraryTimeZone));
    }

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        _root = new ApiFoundationFactory("Development", new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _database.ConnectionString
        });
        _host = _root.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(_clock);
        }));
        await using var db = _database.CreateDbContext();
        await DatabaseSeeder.SeedAsync(db);
        var roleId = await db.Roles.Where(x => x.RoleName == "Assistant").Select(x => x.RoleId).SingleAsync();
        var staff = new StaffUser
        {
            FullName = "Reservation Assistant",
            Username = "reservation.asst",
            Email = "reservation@test.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Reservation#Test123"),
            RoleId = roleId
        };
        var category = await db.MemberCategories.FirstAsync();
        var member = new Member { FullName = "Reservation Member", IdType = category.IdType, IdNumber = "RES-1", Email = "res1@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var inactive = new Member { FullName = "Inactive Member", IdType = category.IdType, IdNumber = "RES-2", Email = "res2@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId, Status = "Inactive" };
        var other = new Member { FullName = "Other Reservation Member", IdType = category.IdType, IdNumber = "RES-3", Email = "res3@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var third = new Member { FullName = "Third Reservation Member", IdType = category.IdType, IdNumber = "RES-4", Email = "res4@test.edu", Phone = "123", MemberCategoryId = category.MemberCategoryId };
        var resource = new Resource
        {
            Title = "Reservation Resource",
            ResourceTypeId = await db.ResourceTypes.Select(x => x.ResourceTypeId).FirstAsync(),
            SubjectCategoryId = await db.SubjectCategories.Select(x => x.SubjectCategoryId).FirstAsync(),
            PublicationYear = 2020
        };
        db.AddRange(staff, member, inactive, other, third, resource);
        await db.SaveChangesAsync();
        (_staff, _member, _inactive, _other, _third, _resource) = (staff.StaffId, member.MemberId, inactive.MemberId, other.MemberId, third.MemberId, resource.ResourceId);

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
        db.Reservations.Add(row);
        await db.SaveChangesAsync();
        return row.ReservationId;
    }

    [Fact]
    public async Task CreatePersistsWaitingReturnsLocationAndEnforcesExactDuplicateMessage()
    {
        using var client = Client();
        var body = new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource };
        using var first = await client.PostAsJsonAsync("/api/v1/reservations", body);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var created = await first.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(created);
        Assert.Equal(1, created!.QueuePosition);
        Assert.Contains($"/api/v1/reservations/{created.ReservationId}", first.Headers.Location?.ToString());

        using var fetched = await client.GetAsync($"/api/v1/reservations/{created.ReservationId}");
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        var detail = await fetched.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.Equal("RES-1", detail!.MemberIdNumber);

        using var duplicate = await client.PostAsJsonAsync("/api/v1/reservations", body);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await duplicate.Content.ReadAsStringAsync();
        Assert.Contains("Reservation already exists", problem);

        await using var db = _database.CreateDbContext();
        var row = await db.Reservations.SingleAsync();
        Assert.Equal("Waiting", row.Status);
        Assert.Equal(_staff, row.CreatedBy);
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
    public async Task CreateRejectsResourceWithAvailableCopyWithExactSrsMessage()
    {
        await using (var db = _database.CreateDbContext())
        {
            db.Copies.Add(new Copy { ResourceId = _resource, Status = "Available" });
            await db.SaveChangesAsync();
        }
        using var client = Client();
        using var response = await client.PostAsJsonAsync("/api/v1/reservations", new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Copies are available; borrow instead", problem);
        await using var verify = _database.CreateDbContext();
        Assert.Empty(await verify.Reservations.ToListAsync());
    }

    [Fact]
    public async Task ConcurrentDuplicateRequestsCreateOneActiveReservation()
    {
        using var firstClient = Client();
        using var secondClient = Client();
        var body = new CreateReservationRequestDto { MemberId = _member, ResourceId = _resource };
        var responses = await Task.WhenAll(
            firstClient.PostAsJsonAsync("/api/v1/reservations", body),
            secondClient.PostAsJsonAsync("/api/v1/reservations", body));
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in responses) response.Dispose();
        await using var db = _database.CreateDbContext();
        Assert.Single(await db.Reservations.Where(x => x.Status == "Waiting").ToListAsync());
    }

    [Fact]
    public async Task CancellationClosesWaitingReservationRejectsNullReasonAndUpdatesQueuePositions()
    {
        var r1 = await AddWaiting(_member, _clock.UtcNow.AddMinutes(-3));
        var r2 = await AddWaiting(_other, _clock.UtcNow.AddMinutes(-2));

        using var client = Client();
        using var nullReason = await client.PutAsync($"/api/v1/reservations/{r1}/cancel",
            new StringContent("""{"reason": null}""", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, nullReason.StatusCode);

        using var cancelled = await client.PutAsJsonAsync($"/api/v1/reservations/{r1}/cancel", new CancelReservationRequestDto { Reason = "Member withdrew" });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        using var repeatCancel = await client.PutAsJsonAsync($"/api/v1/reservations/{r1}/cancel", new CancelReservationRequestDto { Reason = "Again" });
        Assert.Equal(HttpStatusCode.Conflict, repeatCancel.StatusCode);

        using var listResp = await client.GetAsync($"/api/v1/reservations?resourceId={_resource}&status=Waiting");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var paged = await listResp.Content.ReadFromJsonAsync<PagedResult<ReservationDto>>();
        Assert.Single(paged!.Items);
        Assert.Equal(r2, paged.Items[0].ReservationId);
        Assert.Equal(1, paged.Items[0].QueuePosition);

        await using var db = _database.CreateDbContext();
        var row = await db.Reservations.SingleAsync(x => x.ReservationId == r1);
        Assert.Equal("Cancelled", row.Status);
        Assert.Equal("Member withdrew", row.CancelReason);
        Assert.NotNull(row.ClosedAt);
    }

    [Fact]
    public async Task CancelAllocatedReservationReallocatesCopyEvenWhenNextWaitingHasLowerId()
    {
        // R1 (lower ID) starts Waiting while member is inactive/skipped; R2 (higher ID) gets Allocated.
        var r1 = await AddWaiting(_member, _clock.UtcNow.AddMinutes(-10));
        int r2, copyId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var allocated = new Reservation
            {
                ResourceId = _resource,
                MemberId = _other,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddMinutes(-5),
                Status = "Allocated",
                AllocatedCopy = copy,
                AllocatedAt = _clock.UtcNow.AddMinutes(-5),
                CollectionDeadline = _clock.UtcNow.AddHours(10)
            };
            db.Add(allocated);
            await db.SaveChangesAsync();
            r2 = allocated.ReservationId;
            copyId = copy.CopyId;
        }
        Assert.True(r1 < r2);

        using var client = Client();
        using var cancelled = await client.PutAsJsonAsync($"/api/v1/reservations/{r2}/cancel", new CancelReservationRequestDto { Reason = "No longer needed" });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        await using var verify = _database.CreateDbContext();
        Assert.Equal("Cancelled", (await verify.Reservations.SingleAsync(x => x.ReservationId == r2)).Status);
        var reallocated = await verify.Reservations.SingleAsync(x => x.ReservationId == r1);
        Assert.Equal("Allocated", reallocated.Status);
        Assert.Equal(copyId, reallocated.AllocatedCopyId);
        Assert.Equal("Reserved", (await verify.Copies.SingleAsync(x => x.CopyId == copyId)).Status);
        Assert.Contains(await verify.EmailNotifications.ToListAsync(), x => x.ReservationId == r1 && x.Type == "HoldAvailable");
    }

    [Fact]
    public async Task CancelAllocatedReservationWithoutQueueFreesCopyToAvailable()
    {
        int rId, copyId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var allocated = new Reservation
            {
                ResourceId = _resource,
                MemberId = _member,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddMinutes(-5),
                Status = "Allocated",
                AllocatedCopy = copy,
                AllocatedAt = _clock.UtcNow.AddMinutes(-5),
                CollectionDeadline = _clock.UtcNow.AddHours(10)
            };
            db.Add(allocated);
            await db.SaveChangesAsync();
            rId = allocated.ReservationId;
            copyId = copy.CopyId;
        }

        using var client = Client();
        using var cancelled = await client.PutAsJsonAsync($"/api/v1/reservations/{rId}/cancel", new CancelReservationRequestDto { Reason = "Changed mind" });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        await using var verify = _database.CreateDbContext();
        Assert.Equal("Available", (await verify.Copies.SingleAsync(x => x.CopyId == copyId)).Status);
    }

    [Fact]
    public async Task ExpiryAllocatesOldestActiveWaitingMemberAndPersistsNotifications()
    {
        // Distinct members so no single member holds two active reservations on the same resource.
        var winner = await AddWaiting(_other, _clock.UtcNow.AddMinutes(-3));
        var skipped = await AddWaiting(_inactive, _clock.UtcNow.AddMinutes(-2));
        var later = await AddWaiting(_member, _clock.UtcNow.AddMinutes(-1));
        int expiredId, copyId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var expired = new Reservation
            {
                ResourceId = _resource,
                MemberId = _third,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddDays(-1),
                Status = "Allocated",
                AllocatedCopy = copy,
                AllocatedAt = _clock.UtcNow.AddHours(-26),
                CollectionDeadline = _clock.UtcNow.AddHours(-2)
            };
            db.Add(expired);
            await db.SaveChangesAsync();
            expiredId = expired.ReservationId;
            copyId = copy.CopyId;
        }

        using var scope = _host.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IReservationService>().ExpireDueAsync();

        await using var verify = _database.CreateDbContext();
        Assert.Equal("Expired", (await verify.Reservations.SingleAsync(x => x.ReservationId == expiredId)).Status);
        var allocated = await verify.Reservations.SingleAsync(x => x.ReservationId == winner);
        Assert.Equal("Allocated", allocated.Status);
        Assert.Equal(copyId, allocated.AllocatedCopyId);
        Assert.Equal("Waiting", (await verify.Reservations.FindAsync(skipped))!.Status);
        Assert.Equal("Waiting", (await verify.Reservations.FindAsync(later))!.Status);
        Assert.Contains(await verify.EmailNotifications.ToListAsync(), x => x.ReservationId == winner && x.Type == "HoldAvailable");
        Assert.Contains(await verify.EmailNotifications.ToListAsync(), x => x.ReservationId == expiredId && x.Type == "HoldExpired");
    }

    [Fact]
    public async Task ExpiryIsolatesBrokenRowAndContinuesProcessingValidExpiredHold()
    {
        int brokenId, validId, validCopyId;
        await using (var db = _database.CreateDbContext())
        {
            // Broken: copy is Damaged instead of Reserved.
            var brokenCopy = new Copy { ResourceId = _resource, Status = "Damaged" };
            var validCopy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var broken = new Reservation
            {
                ResourceId = _resource,
                MemberId = _other,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddDays(-2),
                Status = "Allocated",
                AllocatedCopy = brokenCopy,
                AllocatedAt = _clock.UtcNow.AddHours(-30),
                CollectionDeadline = _clock.UtcNow.AddHours(-5)
            };
            var valid = new Reservation
            {
                ResourceId = _resource,
                MemberId = _member,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddDays(-1),
                Status = "Allocated",
                AllocatedCopy = validCopy,
                AllocatedAt = _clock.UtcNow.AddHours(-26),
                CollectionDeadline = _clock.UtcNow.AddHours(-1)
            };
            db.AddRange(broken, valid);
            await db.SaveChangesAsync();
            brokenId = broken.ReservationId;
            validId = valid.ReservationId;
            validCopyId = validCopy.CopyId;
        }

        using var scope = _host.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IReservationService>().ExpireDueAsync();

        await using var verify = _database.CreateDbContext();
        Assert.Equal("Allocated", (await verify.Reservations.SingleAsync(x => x.ReservationId == brokenId)).Status);
        Assert.Equal("Expired", (await verify.Reservations.SingleAsync(x => x.ReservationId == validId)).Status);
        Assert.Equal("Available", (await verify.Copies.SingleAsync(x => x.CopyId == validCopyId)).Status);
    }

    [Fact]
    public async Task CollectionReturnsReceiptAndTransitionsReservedCopyAtomically()
    {
        int id, copyId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var row = new Reservation
            {
                ResourceId = _resource,
                MemberId = _member,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddHours(-1),
                Status = "Allocated",
                AllocatedCopy = copy,
                AllocatedAt = _clock.UtcNow.AddHours(-1),
                CollectionDeadline = _clock.UtcNow.AddHours(5)
            };
            db.Add(row);
            await db.SaveChangesAsync();
            id = row.ReservationId;
            copyId = copy.CopyId;
        }

        using var client = Client();
        using var response = await client.PostAsync($"/api/v1/reservations/{id}/collect", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<CollectReservationResultDto>();
        Assert.NotNull(payload);
        Assert.Equal("Collected", payload!.Reservation.Status);
        Assert.Equal(payload.Receipt.LoanId, payload.Reservation.LoanId);
        Assert.Single(payload.Receipt.Items);
        Assert.Equal(copyId, payload.Receipt.Items[0].CopyId);

        await using var verify = _database.CreateDbContext();
        var rowAfter = await verify.Reservations.SingleAsync(x => x.ReservationId == id);
        Assert.Equal("Collected", rowAfter.Status);
        Assert.NotNull(rowAfter.LoanItemId);
        Assert.Equal("Borrowed", (await verify.Copies.SingleAsync(x => x.CopyId == copyId)).Status);
        Assert.Single(await verify.LoanItems.Where(x => x.CopyId == copyId).ToListAsync());
    }

    [Fact]
    public async Task CollectionRejectsExpiredHoldAndIneligibleMember()
    {
        int expiredId, overdueMemberHoldId;
        await using (var db = _database.CreateDbContext())
        {
            var copy1 = new Copy { ResourceId = _resource, Status = "Reserved" };
            var copy2 = new Copy { ResourceId = _resource, Status = "Reserved" };
            var borrowedCopy = new Copy { ResourceId = _resource, Status = "Borrowed" };
            var expired = new Reservation
            {
                ResourceId = _resource,
                MemberId = _member,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddDays(-2),
                Status = "Allocated",
                AllocatedCopy = copy1,
                AllocatedAt = _clock.UtcNow.AddHours(-26),
                CollectionDeadline = _clock.UtcNow.AddMinutes(-1)
            };
            var overdueLoan = new Loan { MemberId = _other, CheckedOutBy = _staff, CheckoutAt = _clock.UtcNow.AddDays(-20) };
            var overdueItem = new LoanItem { Loan = overdueLoan, Copy = borrowedCopy, DueDate = _clock.LibraryToday.AddDays(-2), Status = "Overdue" };
            var hold = new Reservation
            {
                ResourceId = _resource,
                MemberId = _other,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddHours(-2),
                Status = "Allocated",
                AllocatedCopy = copy2,
                AllocatedAt = _clock.UtcNow.AddHours(-2),
                CollectionDeadline = _clock.UtcNow.AddHours(6)
            };
            db.AddRange(expired, overdueItem, hold);
            await db.SaveChangesAsync();
            expiredId = expired.ReservationId;
            overdueMemberHoldId = hold.ReservationId;
        }

        using var client = Client();
        using var r1 = await client.PostAsync($"/api/v1/reservations/{expiredId}/collect", null);
        Assert.Equal(HttpStatusCode.Conflict, r1.StatusCode);
        using var r2 = await client.PostAsync($"/api/v1/reservations/{overdueMemberHoldId}/collect", null);
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
    }

    [Fact]
    public async Task CollectionDatabaseFailureRollsBackLoanReservationAndCopyChanges()
    {
        int id, copyId;
        await using (var db = _database.CreateDbContext())
        {
            var copy = new Copy { ResourceId = _resource, Status = "Reserved" };
            var existingLoan = new Loan { MemberId = _third, CheckedOutBy = _staff, CheckoutAt = _clock.UtcNow.AddDays(-3) };
            // Pre-insert an open LoanItem on the same copy to force failure on the second SaveChanges (after Loan insert).
            var openItem = new LoanItem { Loan = existingLoan, Copy = copy, DueDate = _clock.LibraryToday.AddDays(5), Status = "Active" };
            var row = new Reservation
            {
                ResourceId = _resource,
                MemberId = _member,
                CreatedBy = _staff,
                CreatedAt = _clock.UtcNow.AddHours(-1),
                Status = "Allocated",
                AllocatedCopy = copy,
                AllocatedAt = _clock.UtcNow.AddHours(-1),
                CollectionDeadline = _clock.UtcNow.AddHours(5)
            };
            db.AddRange(openItem, row);
            await db.SaveChangesAsync();
            id = row.ReservationId;
            copyId = copy.CopyId;
        }

        using var client = Client();
        using var response = await client.PostAsync($"/api/v1/reservations/{id}/collect", null);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        await using var verify = _database.CreateDbContext();
        Assert.Equal("Allocated", (await verify.Reservations.SingleAsync(x => x.ReservationId == id)).Status);
        Assert.Equal("Reserved", (await verify.Copies.SingleAsync(x => x.CopyId == copyId)).Status);
        Assert.Single(await verify.Loans.ToListAsync());
    }

    [Fact]
    public async Task ReturnServiceAllocatesWaitingReservationAndDamagedReturnDoesNot()
    {
        var waitingId = await AddWaiting(_other, _clock.UtcNow.AddMinutes(-10));
        int goodItemId, damagedItemId, goodCopyId, damagedCopyId;
        await using (var db = _database.CreateDbContext())
        {
            var goodCopy = new Copy { ResourceId = _resource, Status = "Borrowed" };
            var damagedCopy = new Copy { ResourceId = _resource, Status = "Borrowed" };
            var loan = new Loan { MemberId = _member, CheckedOutBy = _staff, CheckoutAt = _clock.UtcNow.AddDays(-5) };
            var goodItem = new LoanItem { Loan = loan, Copy = goodCopy, DueDate = _clock.LibraryToday.AddDays(5), Status = "Active" };
            var damagedItem = new LoanItem { Loan = loan, Copy = damagedCopy, DueDate = _clock.LibraryToday.AddDays(5), Status = "Active" };
            db.AddRange(goodItem, damagedItem);
            await db.SaveChangesAsync();
            goodItemId = goodItem.LoanItemId;
            damagedItemId = damagedItem.LoanItemId;
            goodCopyId = goodCopy.CopyId;
            damagedCopyId = damagedCopy.CopyId;
        }

        using var client = Client();
        using var dmgResp = await client.PostAsJsonAsync("/api/v1/returns", new ReturnRequestDto { LoanItemId = damagedItemId, ReturnCondition = "Damaged", ReturnNote = "Torn cover" });
        Assert.Equal(HttpStatusCode.OK, dmgResp.StatusCode);
        using (var db = _database.CreateDbContext())
        {
            Assert.Equal("Damaged", (await db.Copies.SingleAsync(x => x.CopyId == damagedCopyId)).Status);
            Assert.Equal("Waiting", (await db.Reservations.SingleAsync(x => x.ReservationId == waitingId)).Status);
        }

        using var goodResp = await client.PostAsJsonAsync("/api/v1/returns", new ReturnRequestDto { LoanItemId = goodItemId, ReturnCondition = "Good" });
        Assert.Equal(HttpStatusCode.OK, goodResp.StatusCode);
        await using var verify = _database.CreateDbContext();
        Assert.Equal("Reserved", (await verify.Copies.SingleAsync(x => x.CopyId == goodCopyId)).Status);
        var allocated = await verify.Reservations.SingleAsync(x => x.ReservationId == waitingId);
        Assert.Equal("Allocated", allocated.Status);
        Assert.Equal(goodCopyId, allocated.AllocatedCopyId);
        Assert.Contains(await verify.EmailNotifications.ToListAsync(), x => x.ReservationId == waitingId && x.Type == "HoldAvailable");
    }
}
